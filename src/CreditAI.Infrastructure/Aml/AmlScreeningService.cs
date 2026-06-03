using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Aml;

public sealed class AmlScreeningService : IAmlScreeningService
{
    private readonly CreditAiDbContext _dbContext;
    private readonly IWorldCheckScreeningClient _worldCheck;

    public AmlScreeningService(CreditAiDbContext dbContext, IWorldCheckScreeningClient worldCheck)
    {
        _dbContext = dbContext;
        _worldCheck = worldCheck;
    }

    public async Task<AmlScreeningResult> ScreenAsync(AmlScreeningCommand command, CancellationToken ct)
    {
        var existing = await _dbContext.AmlCases
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.RequestId == command.RequestId, ct);

        if (existing is not null)
            return MapToResult(existing);

        var wc = await _worldCheck.ScreenAsync(
            new WorldCheckScreeningRequest(
                command.RequestId,
                command.ApplicantType,
                command.Segment,
                command.Purpose),
            ct);

        var sanctionsHit = wc.SanctionsHit;
        var pepFlag = wc.PepFlag;
        var riskRating = AmlSolvencyCompliancePolicy.ResolveRiskRating(
            sanctionsHit,
            pepFlag,
            command.AmountRequested);

        var riskFactors = AmlSolvencyCompliancePolicy.BuildDocumentedRiskFactors(
            sanctionsHit,
            pepFlag,
            riskRating,
            command.AmountRequested);

        var screeningRefs = new Dictionary<string, string>
        {
            ["provider"] = wc.ProviderReference.StartsWith("WC-STUB", StringComparison.Ordinal)
                ? "WORLD-CHECK-STUB"
                : "WORLD-CHECK",
            ["reference"] = wc.ProviderReference,
            ["screenedAt"] = DateTimeOffset.UtcNow.ToString("O"),
            ["riskFactors"] = string.Join("; ", riskFactors)
        };

        var entity = new AmlCaseEntity
        {
            Id = Guid.NewGuid(),
            RequestId = command.RequestId,
            RiskRating = riskRating,
            SanctionsHit = sanctionsHit,
            PepFlag = pepFlag,
            ScreeningRefsJson = JsonSerializer.Serialize(screeningRefs),
            UifReported = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.AmlCases.Add(entity);
        await AppendAuditLogAsync("AML_SCREENED", command.RequestId, new
        {
            command.RequestId,
            entity.RiskRating,
            entity.SanctionsHit,
            entity.PepFlag
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

        return new AmlScreeningResult(
            entity.Id,
            entity.RequestId,
            entity.RiskRating,
            entity.SanctionsHit,
            entity.PepFlag,
            PipelineBlocked: entity.SanctionsHit,
            screeningRefs);
    }

    public async Task<IReadOnlyList<AmlCaseDto>> GetCasesAsync(int take, CancellationToken ct)
    {
        var clampedTake = Math.Clamp(take, 1, 200);
        var items = await _dbContext.AmlCases
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(clampedTake)
            .ToListAsync(ct);

        return items.Select(MapToDto).ToList();
    }

    public async Task<AmlCaseDto?> GetCaseByRequestIdAsync(Guid requestId, CancellationToken ct)
    {
        var entity = await _dbContext.AmlCases
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(x => x.RequestId == requestId, ct);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<AmlCaseDto> ReportToUifAsync(ReportAmlToUifCommand command, CancellationToken ct)
    {
        var entity = await _dbContext.AmlCases.FirstOrDefaultAsync(x => x.Id == command.CaseId, ct)
            ?? throw new InvalidOperationException("Caso AML não encontrado.");

        if (entity.UifReported)
            throw new InvalidOperationException("Caso AML já reportado à UIF.");

        entity.UifReported = true;
        entity.UifReportRef = $"UIF-{DateTimeOffset.UtcNow:yyyyMMdd}-{entity.Id:N}"[..32];

        await AppendAuditLogAsync("AML_UIF_REPORTED", entity.RequestId, new
        {
            entity.Id,
            entity.RequestId,
            entity.UifReportRef,
            command.ReportedBy
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

        return MapToDto(entity);
    }

    private static AmlScreeningResult MapToResult(AmlCaseEntity entity)
    {
        var refs = JsonSerializer.Deserialize<Dictionary<string, string>>(entity.ScreeningRefsJson)
            ?? new Dictionary<string, string>();

        return new AmlScreeningResult(
            entity.Id,
            entity.RequestId,
            entity.RiskRating,
            entity.SanctionsHit,
            entity.PepFlag,
            entity.SanctionsHit,
            refs);
    }

    private static AmlCaseDto MapToDto(AmlCaseEntity entity) =>
        new(
            entity.Id,
            entity.RequestId,
            entity.RiskRating,
            entity.SanctionsHit,
            entity.PepFlag,
            entity.UifReported,
            entity.UifReportRef,
            entity.CreatedAt);

    private Task AppendAuditLogAsync(string eventType, Guid entityId, object payload, CancellationToken ct) =>
        AuditLogChainHelper.AppendAsync(
            _dbContext,
            eventType,
            "AmlCase",
            entityId,
            JsonSerializer.Serialize(payload),
            ct);
}
