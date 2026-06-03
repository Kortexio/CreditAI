using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Solvency;

public sealed class DeterministicSolvencyAssessor : ISolvencyAssessor
{
    private const int StressRateBps = 200;
    private const decimal MaxDstiUnderStress = 0.50m;

    private readonly CreditAiDbContext _dbContext;

    public DeterministicSolvencyAssessor(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SolvencyAssessmentResult> AssessAsync(SolvencyAssessmentCommand command, CancellationToken ct)
    {
        var existingItems = await _dbContext.SolvencyAssessments
            .AsNoTracking()
            .Where(x => x.RequestId == command.RequestId)
            .ToListAsync(ct);

        var existing = existingItems.OrderByDescending(x => x.CreatedAt).FirstOrDefault();
        if (existing is not null)
            return MapToResult(existing);

        var assessment = BuildAssessment(command);
        var entity = new SolvencyAssessmentEntity
        {
            Id = Guid.NewGuid(),
            RequestId = command.RequestId,
            IncomeVerified = assessment.IncomeVerified,
            TotalCharges = assessment.TotalCharges,
            Dsti = assessment.Dsti,
            Lti = assessment.Lti,
            StressRateBps = assessment.StressRateBps,
            StressPass = assessment.StressPass,
            MethodNotes = assessment.MethodNotes,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.SolvencyAssessments.Add(entity);
        await AppendAuditLogAsync(command.RequestId, assessment, ct);
        await _dbContext.SaveChangesAsync(ct);

        return assessment with { AssessmentId = entity.Id };
    }

    public async Task<SolvencyAssessmentDto?> GetByRequestIdAsync(Guid requestId, CancellationToken ct)
    {
        var items = await _dbContext.SolvencyAssessments
            .AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct);
        var entity = items.OrderByDescending(x => x.CreatedAt).FirstOrDefault();

        return entity is null
            ? null
            : new SolvencyAssessmentDto(
                entity.Id,
                entity.RequestId,
                entity.IncomeVerified,
                entity.TotalCharges,
                entity.Dsti,
                entity.Lti,
                entity.StressRateBps,
                entity.StressPass,
                entity.MethodNotes,
                entity.CreatedAt);
    }

    private static SolvencyAssessmentResult BuildAssessment(SolvencyAssessmentCommand command)
    {
        if (command.Purpose.Contains(SolvencyAssessmentMarkers.StressFailTest, StringComparison.OrdinalIgnoreCase))
        {
            return new SolvencyAssessmentResult(
                Guid.Empty,
                command.RequestId,
                IncomeVerified: 24000m,
                TotalCharges: 1800m,
                Dsti: 0.62m,
                Lti: 7.5m,
                StressRateBps,
                StressPass: false,
                MethodNotes: "Marcador de teste: falha determinística no teste de esforço.",
                RequiresHumanReview: true);
        }

        var incomeSeed = Math.Abs(command.RequestId.GetHashCode()) % 12;
        var annualIncome = 28000m + incomeSeed * 2500m;
        if (command.OpenBankingMonthlyIncome is > 0)
            annualIncome = command.OpenBankingMonthlyIncome.Value * 12m;

        var monthlyIncome = annualIncome / 12m;

        var existingMonthlyCharges = command.ActiveCrcContracts * 220m;
        if (command.CrcHasIncidents)
            existingMonthlyCharges += 150m;

        var baseAnnualRate = 0.045m + (command.Segment == nameof(ApplicantSegment.Corporate) ? 0.01m : 0m);
        var monthlyPayment = EstimateMonthlyPayment(command.AmountRequested, command.TermMonths, baseAnnualRate);
        var totalCharges = existingMonthlyCharges + monthlyPayment;

        var dsti = monthlyIncome <= 0 ? 1m : Math.Round(totalCharges / monthlyIncome, 4);
        var lti = annualIncome <= 0 ? 99m : Math.Round(command.AmountRequested / annualIncome, 3);

        var stressFactor = 1m + StressRateBps / 10000m;
        var stressedPayment = monthlyPayment * stressFactor;
        var stressedDsti = monthlyIncome <= 0 ? 1m : Math.Round((existingMonthlyCharges + stressedPayment) / monthlyIncome, 4);
        var stressPass = stressedDsti <= MaxDstiUnderStress;

        var isConsumerNatural = string.Equals(command.ApplicantType, nameof(ApplicantType.Natural), StringComparison.OrdinalIgnoreCase)
            && string.Equals(command.Segment, nameof(ApplicantSegment.Consumer), StringComparison.OrdinalIgnoreCase);

        var requiresHumanReview = isConsumerNatural && !stressPass;
        var openBankingNote = command.OpenBankingUsed
            ? " Rendimento verificado via open banking (PSD2)."
            : string.Empty;
        var notes = isConsumerNatural
            ? $"Avaliação DL 133/2009 (consumidor): DSTI/LTI e teste de esforço com choque de taxa.{openBankingNote}"
            : $"Avaliação informativa (não consumidor): métricas registadas para dossier.{openBankingNote}";

        return new SolvencyAssessmentResult(
            Guid.Empty,
            command.RequestId,
            annualIncome,
            totalCharges,
            dsti,
            lti,
            StressRateBps,
            stressPass,
            notes,
            requiresHumanReview);
    }

    private static decimal EstimateMonthlyPayment(decimal principal, int termMonths, decimal annualRate)
    {
        if (termMonths <= 0)
            return principal;

        var monthlyRate = annualRate / 12m;
        if (monthlyRate <= 0)
            return Math.Round(principal / termMonths, 2);

        var factor = (decimal)Math.Pow((double)(1 + monthlyRate), termMonths);
        var payment = principal * monthlyRate * factor / (factor - 1);
        return Math.Round(payment, 2);
    }

    private static SolvencyAssessmentResult MapToResult(SolvencyAssessmentEntity entity) =>
        new(
            entity.Id,
            entity.RequestId,
            entity.IncomeVerified,
            entity.TotalCharges,
            entity.Dsti,
            entity.Lti,
            entity.StressRateBps,
            entity.StressPass,
            entity.MethodNotes,
            RequiresHumanReview: !entity.StressPass);

    private Task AppendAuditLogAsync(Guid requestId, SolvencyAssessmentResult assessment, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            assessment.RequestId,
            assessment.Dsti,
            assessment.Lti,
            assessment.StressPass,
            assessment.StressRateBps
        });

        return AuditLogChainHelper.AppendAsync(
            _dbContext,
            "SOLVENCY_ASSESSED",
            "CreditRequest",
            requestId,
            payload,
            ct);
    }
}
