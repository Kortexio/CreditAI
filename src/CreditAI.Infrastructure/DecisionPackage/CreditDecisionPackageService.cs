using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using Microsoft.Extensions.Options;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.DecisionPackage;

public sealed class CreditDecisionPackageService : ICreditDecisionPackageService
{
    private readonly CreditAiDbContext _dbContext;
    private readonly F1ComplianceOptions _f1Options;

    public CreditDecisionPackageService(CreditAiDbContext dbContext)
        : this(dbContext, Options.Create(new F1ComplianceOptions()))
    {
    }

    public CreditDecisionPackageService(CreditAiDbContext dbContext, IOptions<F1ComplianceOptions> f1Options)
    {
        _dbContext = dbContext;
        _f1Options = f1Options.Value;
    }

    public async Task<CreditPackagePersistResult> PersistScoreAndProposalAsync(
        PersistCreditPackageCommand command,
        CancellationToken ct)
    {
        var request = await _dbContext.CreditRequests.FirstOrDefaultAsync(x => x.Id == command.RequestId, ct)
            ?? throw new InvalidOperationException("Pedido de credito nao encontrado.");

        var existingProposal = (await _dbContext.CreditProposals
            .AsNoTracking()
            .Where(x => x.RequestId == command.RequestId)
            .ToListAsync(ct))
            .OrderByDescending(x => x.GeneratedAt)
            .FirstOrDefault();

        if (existingProposal is not null)
        {
            return new CreditPackagePersistResult(
                command.RequestId,
                existingProposal.ScoreId,
                existingProposal.Id,
                MapProcessPhase(request.Status),
                existingProposal.AiRecommendation);
        }

        var scoreEntity = new CreditScoreEntity
        {
            Id = Guid.NewGuid(),
            RequestId = command.RequestId,
            ScorePoints = command.Score.ScorePoints,
            Pd12m = (decimal)command.Score.Pd12m,
            RiskClass = command.Score.RiskClass.ToString().ToUpperInvariant(),
            ReasonCodesJson = JsonSerializer.Serialize(command.Score.ReasonCodes),
            ShapValuesJson = JsonSerializer.Serialize(command.Score.Shap),
            ModelVersion = command.OutputModelVersion,
            FeatureSnapshotHash = command.Score.FeatureSnapshotHash,
            ChallengerVersion = command.ChallengerModelVersion,
            ChallengerPd12m = command.ChallengerPd12m.HasValue ? (decimal)command.ChallengerPd12m.Value : null,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var proposalEntity = new CreditProposalEntity
        {
            Id = Guid.NewGuid(),
            RequestId = command.RequestId,
            ScoreId = scoreEntity.Id,
            LimitSuggested = command.Proposal.SuggestedLimit,
            TermMonths = command.Proposal.TermMonths,
            RateSpreadBps = command.Proposal.RateSpreadBps,
            GuaranteesJson = "[]",
            CovenantsJson = "[]",
            NarrativeDossier = NarrativeCompliancePolicy.PersistableNarrativeText(
                command.Narrative,
                command.NarrativeGrounded),
            NarrativeGrounded = command.NarrativeGrounded,
            LlmModelVersion = command.LlmModelVersion,
            AiRecommendation = command.AiRecommendation,
            GeneratedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CreditScores.Add(scoreEntity);
        _dbContext.CreditProposals.Add(proposalEntity);

        if (!string.Equals(request.Status, CreditRequestStatus.HumanReview.ToString().ToUpperInvariant(), StringComparison.OrdinalIgnoreCase))
        {
            request.Status = CreditRequestStatus.Scored.ToString().ToUpperInvariant();
            request.ConcurrencyVersion++;
        }

        await AppendAuditLogAsync("CREDIT_PACKAGE_PERSISTED", command.RequestId, new
        {
            command.RequestId,
            ScoreId = scoreEntity.Id,
            ProposalId = proposalEntity.Id,
            command.AiRecommendation
        }, ct);

        await _dbContext.SaveChangesAsync(ct);

        return new CreditPackagePersistResult(
            command.RequestId,
            scoreEntity.Id,
            proposalEntity.Id,
            MapProcessPhase(request.Status),
            command.AiRecommendation);
    }

    public async Task<CreditProcessPackageDto?> GetProcessPackageAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _dbContext.CreditRequests.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (request is null)
            return null;

        var score = (await _dbContext.CreditScores.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct))
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefault();

        var proposal = (await _dbContext.CreditProposals.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct))
            .OrderByDescending(x => x.GeneratedAt)
            .FirstOrDefault();

        var decision = (await _dbContext.CreditDecisions.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct))
            .OrderByDescending(x => x.DecidedAt)
            .FirstOrDefault();

        ApplicantExplanationEntity? explanation = null;
        if (decision is not null)
        {
            explanation = await _dbContext.ApplicantExplanations.AsNoTracking()
                .FirstOrDefaultAsync(x => x.DecisionId == decision.Id, ct);
        }

        return new CreditProcessPackageDto(
            requestId,
            request.Status,
            ResolveProcessPhase(request.Status, proposal is not null, decision is not null),
            score?.Id,
            score?.ScorePoints,
            score?.RiskClass,
            score?.ModelVersion,
            proposal?.Id,
            proposal?.LimitSuggested,
            proposal?.TermMonths,
            proposal?.RateSpreadBps,
            proposal?.AiRecommendation,
            proposal?.NarrativeDossier,
            proposal?.NarrativeGrounded,
            decision?.Id,
            decision?.Decision,
            decision?.Justification,
            decision?.OverrideFlag,
            decision?.DecidedAt,
            explanation?.Id,
            explanation?.DeliveredAt.HasValue,
            explanation?.RightToContest);
    }

    public async Task<CreditFinalDecisionDto> FinalizeDecisionAsync(
        FinalizeCreditDecisionCommand command,
        CancellationToken ct)
    {
        var existingDecision = await _dbContext.CreditDecisions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.RequestId == command.RequestId, ct);

        if (existingDecision is not null)
        {
            var existingExplanation = await _dbContext.ApplicantExplanations
                .AsNoTracking()
                .FirstAsync(x => x.DecisionId == existingDecision.Id, ct);

            return new CreditFinalDecisionDto(
                command.RequestId,
                existingDecision.Id,
                existingDecision.ProposalId,
                existingDecision.Decision,
                existingDecision.AiRecommendation,
                existingDecision.OverrideFlag,
                existingExplanation.Id,
                existingDecision.DecidedAt);
        }

        var proposalCandidates = await _dbContext.CreditProposals
            .Include(x => x.Score)
            .Where(x => x.RequestId == command.RequestId)
            .ToListAsync(ct);
        var proposal = proposalCandidates.OrderByDescending(x => x.GeneratedAt).FirstOrDefault()
            ?? throw new InvalidOperationException(
                "Pacote de decisao incompleto: proposta nao encontrada. Execute o pipeline antes de finalizar.");

        var finalDecision = NormalizeDecision(command.Decision, proposal.AiRecommendation, command.UseAiRecommendationWhenAligned);

        if (command.OverrideFlag && string.Equals(finalDecision, proposal.AiRecommendation, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("OverrideFlag exige decisao diferente da recomendacao da IA.");

        if (!command.OverrideFlag
            && !string.Equals(finalDecision, proposal.AiRecommendation, StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(command.Justification))
        {
            throw new InvalidOperationException("Justificacao obrigatoria quando a decisao diverge da recomendacao da IA.");
        }

        var request = await _dbContext.CreditRequests.FirstAsync(x => x.Id == command.RequestId, ct);
        await EnforceF1FinalizeGateAsync(command, request, proposal, finalDecision, ct);
        var decidedById = CreateUserId(command.DecidedBy);

        var decisionEntity = new CreditDecisionEntity
        {
            Id = Guid.NewGuid(),
            RequestId = command.RequestId,
            ProposalId = proposal.Id,
            DecidedBy = decidedById,
            DecidedByReviewer = command.DecidedBy,
            Decision = finalDecision,
            Justification = command.Justification,
            AiRecommendation = proposal.AiRecommendation,
            OverrideFlag = command.OverrideFlag,
            ReviewDurationMs = command.ReviewDurationMs,
            ModelVersion = proposal.Score?.ModelVersion ?? "unknown",
            DecidedAt = DateTimeOffset.UtcNow
        };

        var mainFactors = BuildExplanationFactors(proposal.Score?.ReasonCodesJson);
        var explanationEntity = new ApplicantExplanationEntity
        {
            Id = Guid.NewGuid(),
            DecisionId = decisionEntity.Id,
            MainFactorsJson = JsonSerializer.Serialize(mainFactors),
            RightToContest =
                "Pode solicitar revisao humana, contestar a decisao e obter esclarecimentos adicionais nos termos do Art. 22. do RGPD.",
            DeliveredAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CreditDecisions.Add(decisionEntity);
        _dbContext.ApplicantExplanations.Add(explanationEntity);

        request.Status = CreditRequestStatus.Decided.ToString().ToUpperInvariant();
        request.ConcurrencyVersion++;

        var reviewCase = await _dbContext.HumanReviewCases
            .FirstOrDefaultAsync(x => x.RequestId == command.RequestId, ct);
        if (reviewCase is not null)
            _dbContext.HumanReviewCases.Remove(reviewCase);

        await AppendAuditLogAsync("CREDIT_DECISION_FINALIZED", command.RequestId, new
        {
            command.RequestId,
            DecisionId = decisionEntity.Id,
            decisionEntity.Decision,
            decisionEntity.OverrideFlag,
            ExplanationId = explanationEntity.Id
        }, ct);

        await AppendAuditLogAsync("APPLICANT_EXPLANATION_CREATED", command.RequestId, new
        {
            ExplanationId = explanationEntity.Id,
            DecisionId = decisionEntity.Id,
            DeliveredAt = explanationEntity.DeliveredAt
        }, ct);

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("Conflito concorrente ao finalizar decisao de credito.", ex);
        }

        return new CreditFinalDecisionDto(
            command.RequestId,
            decisionEntity.Id,
            proposal.Id,
            decisionEntity.Decision,
            proposal.AiRecommendation,
            decisionEntity.OverrideFlag,
            explanationEntity.Id,
            decisionEntity.DecidedAt);
    }

    private async Task EnforceF1FinalizeGateAsync(
        FinalizeCreditDecisionCommand command,
        CreditRequestEntity request,
        CreditProposalEntity proposal,
        string finalDecision,
        CancellationToken ct)
    {
        var applicantType = Enum.Parse<ApplicantType>(request.ApplicantType, true);
        var segment = Enum.Parse<ApplicantSegment>(request.Segment, true);
        var riskClass = proposal.Score?.RiskClass;
        var pd12m = proposal.Score is not null ? (double?)proposal.Score.Pd12m : null;

        var requiresMandatoryReview =
            ConsumerCreditF1Policy.RequiresMandatoryHumanReview(
                applicantType,
                segment,
                proposal.AiRecommendation,
                pd12m,
                riskClass,
                _f1Options.MaxPd12mConsumer)
            || ConsumerCreditF1Policy.RequiresMandatoryHumanReview(
                applicantType,
                segment,
                finalDecision,
                pd12m,
                riskClass,
                _f1Options.MaxPd12mConsumer);

        var inHumanReviewQueue = await _dbContext.HumanReviewCases
            .AnyAsync(x => x.RequestId == command.RequestId, ct);

        var statusIsHumanReview = string.Equals(
            request.Status,
            CreditRequestStatus.HumanReview.ToString(),
            StringComparison.OrdinalIgnoreCase);

        if ((requiresMandatoryReview || inHumanReviewQueue || statusIsHumanReview) && !command.HumanReviewCompleted)
        {
            throw new InvalidOperationException(
                "Revisao humana obrigatoria (Art. 22 RGPD) antes de finalizar. Utilize a fila de revisao humana.");
        }

        if (requiresMandatoryReview && command.HumanReviewCompleted
            && command.ReviewDurationMs < _f1Options.MinReviewDurationMs)
        {
            throw new InvalidOperationException(
                $"ReviewDurationMs minimo para revisao significativa: {_f1Options.MinReviewDurationMs} ms.");
        }
    }

    private static string NormalizeDecision(string decision, string aiRecommendation, bool useAiWhenAligned)
    {
        var normalized = decision.Trim().ToUpperInvariant();
        if (useAiWhenAligned
            && (string.IsNullOrWhiteSpace(normalized) || normalized is "AUTO" or "AI"))
        {
            return aiRecommendation.Trim().ToUpperInvariant();
        }

        return normalized switch
        {
            "APPROVED" or "APROVADO" => "APPROVED",
            "CONDITIONAL" or "CONDICIONAL" => "CONDITIONAL",
            "REFUSED" or "RECUSADO" or "DENIED" => "REFUSED",
            _ => throw new InvalidOperationException("Decisao invalida. Use APPROVED, CONDITIONAL ou REFUSED.")
        };
    }

    private static IReadOnlyList<ExplanationFactorDto> BuildExplanationFactors(string? reasonCodesJson)
    {
        if (string.IsNullOrWhiteSpace(reasonCodesJson))
            return [new ExplanationFactorDto("GENERAL", "Avaliacao de risco de credito com base em dados verificados.", 1.0)];

        try
        {
            var codes = JsonSerializer.Deserialize<List<ReasonCodeSnapshot>>(reasonCodesJson);
            if (codes is null || codes.Count == 0)
                return [new ExplanationFactorDto("GENERAL", "Avaliacao de risco de credito.", 1.0)];

            return codes.Select(c => new ExplanationFactorDto(
                c.Code,
                c.Description,
                c.Weight)).ToList();
        }
        catch
        {
            return [new ExplanationFactorDto("GENERAL", "Avaliacao de risco de credito.", 1.0)];
        }
    }

    private static Guid CreateUserId(string reviewer)
    {
        if (Guid.TryParse(reviewer, out var parsed))
            return parsed;

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(reviewer));
        var bytes = new byte[16];
        Array.Copy(hash, bytes, 16);
        return new Guid(bytes);
    }

    private static string MapProcessPhase(string status) =>
        ResolveProcessPhase(status, hasProposal: true, hasDecision: false);

    private static string ResolveProcessPhase(
        string status,
        CreditProposalEntity? proposal,
        CreditDecisionEntity? decision) =>
        ResolveProcessPhase(
            status,
            proposal is not null,
            decision is not null);

    private static string ResolveProcessPhase(string status, bool hasProposal, bool hasDecision)
    {
        if (hasDecision
            || string.Equals(status, CreditRequestStatus.Decided.ToString(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "DECIDED", StringComparison.OrdinalIgnoreCase))
            return "DECIDED";

        if (string.Equals(status, CreditRequestStatus.HumanReview.ToString(), StringComparison.OrdinalIgnoreCase))
            return hasProposal ? "AWAITING_HUMAN_REVIEW" : "AWAITING_HUMAN_REVIEW";

        if (hasProposal
            || string.Equals(status, CreditRequestStatus.Scored.ToString(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "SCORED", StringComparison.OrdinalIgnoreCase))
            return "PACKAGE_READY";

        return "INTAKE";
    }

    private Task AppendAuditLogAsync(string eventType, Guid entityId, object payload, CancellationToken ct) =>
        AuditLogChainHelper.AppendAsync(
            _dbContext,
            eventType,
            "CreditRequest",
            entityId,
            JsonSerializer.Serialize(payload),
            ct);

    private sealed record ReasonCodeSnapshot(string Code, string Description, double Weight);
}
