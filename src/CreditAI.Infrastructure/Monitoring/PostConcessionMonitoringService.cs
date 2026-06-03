using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Monitoring;

public sealed class PostConcessionMonitoringService : IEarlyWarningMonitorService
{
    private readonly CreditAiDbContext _dbContext;
    private readonly IEnumerable<IDataProvider> _dataProviders;

    public PostConcessionMonitoringService(CreditAiDbContext dbContext, IEnumerable<IDataProvider> dataProviders)
    {
        _dbContext = dbContext;
        _dataProviders = dataProviders;
    }

    public async Task<EarlyWarningEvaluationResult> EvaluatePostConcessionAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _dbContext.CreditRequests.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requestId, ct)
            ?? throw new InvalidOperationException("Pedido de credito nao encontrado.");

        var decision = (await _dbContext.CreditDecisions.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct))
            .OrderByDescending(x => x.DecidedAt)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Monitorizacao pos-concessao requer decisao finalizada.");

        var solvency = (await _dbContext.SolvencyAssessments.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct))
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefault();

        var detected = new List<EarlyWarningSignalEntity>();

        if (request.Purpose.Contains(EarlyWarningMarkers.PaymentDelay30, StringComparison.OrdinalIgnoreCase))
        {
            detected.Add(CreateSignal(requestId, "PAYMENT_DELAY", "HIGH",
                "Atraso de pagamento >= 30 dias (simulacao EWI).",
                new { daysPastDue = 30 }));
        }

        if (request.Purpose.Contains(EarlyWarningMarkers.OpenBankingStress, StringComparison.OrdinalIgnoreCase))
        {
            detected.Add(CreateSignal(requestId, "OPEN_BANKING_STRESS", "HIGH",
                "Queda de estabilidade de rendimento via open banking.",
                new { incomeStabilityIndex = 0.42 }));
        }
        else
        {
            await TryAddOpenBankingStressSignalAsync(request, detected, ct);
        }

        if (solvency is not null && solvency.Dsti >= CompetitiveMonitoringPolicy.DstiAlertThreshold)
        {
            detected.Add(CreateSignal(requestId, "DSTI_DETERIORATION", "MEDIUM",
                $"DSTI elevado ({solvency.Dsti:P1}) face ao limiar de alerta.",
                new { solvency.Dsti, threshold = CompetitiveMonitoringPolicy.DstiAlertThreshold }));
        }

        if (request.Purpose.Contains(EarlyWarningMarkers.DstiDeterioration, StringComparison.OrdinalIgnoreCase))
        {
            detected.Add(CreateSignal(requestId, "DSTI_DETERIORATION", "HIGH",
                "Marcador de teste: deterioracao de DSTI pos-concessao.",
                new { marker = EarlyWarningMarkers.DstiDeterioration }));
        }

        if (decision.OverrideFlag && string.Equals(decision.Decision, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            detected.Add(CreateSignal(requestId, "OVERRIDE_FOLLOWUP", "LOW",
                "Concessao com override humano — acompanhamento reforcado.",
                new { decision.Decision, decision.OverrideFlag }));
        }

        var existingTypes = await _dbContext.EarlyWarningSignals.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .Select(x => x.SignalType)
            .ToListAsync(ct);

        var newSignals = detected.Where(s => !existingTypes.Contains(s.SignalType)).ToList();
        if (newSignals.Count > 0)
        {
            _dbContext.EarlyWarningSignals.AddRange(newSignals);
            await AppendAuditLogAsync("EWI_SIGNALS_DETECTED", requestId, new
            {
                requestId,
                count = newSignals.Count,
                types = newSignals.Select(x => x.SignalType).ToArray()
            }, ct);
        }

        var addedToWatchlist = false;
        var escalated = false;
        var requiresWatchlist = CompetitiveMonitoringPolicy.RequiresWatchlistEntry(
            newSignals.Select(s => s.Severity));

        if (requiresWatchlist)
        {
            var onWatchlist = await _dbContext.WatchlistEntries
                .AnyAsync(x => x.RequestId == requestId && x.Status == CompetitiveMonitoringPolicy.WatchlistActiveStatus, ct);

            if (!onWatchlist)
            {
                var reason = string.Join("; ", newSignals.Select(x => x.SignalType));
                _dbContext.WatchlistEntries.Add(new WatchlistEntryEntity
                {
                    Id = Guid.NewGuid(),
                    RequestId = requestId,
                    Status = CompetitiveMonitoringPolicy.WatchlistActiveStatus,
                    Reason = reason,
                    EscalatedToHumanReview = false,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                addedToWatchlist = true;

                await AppendAuditLogAsync("WATCHLIST_ADDED", requestId, new { requestId, reason }, ct);
            }

            if (CompetitiveMonitoringPolicy.RequiresHumanReviewEscalation(newSignals.Select(s => s.Severity)))
            {
                escalated = await EscalateToHumanReviewAsync(requestId, reason: "EWI HIGH — revisao pos-concessao", ct);
                var entry = await _dbContext.WatchlistEntries
                    .FirstOrDefaultAsync(x => x.RequestId == requestId && x.Status == CompetitiveMonitoringPolicy.WatchlistActiveStatus, ct);
                if (entry is not null)
                {
                    entry.EscalatedToHumanReview = escalated;
                    entry.Reason = $"{entry.Reason} | escalado";
                }
            }
        }

        if (newSignals.Count > 0 || addedToWatchlist)
            await _dbContext.SaveChangesAsync(ct);

        var allSignals = await _dbContext.EarlyWarningSignals.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct);

        return new EarlyWarningEvaluationResult(
            requestId,
            allSignals.OrderByDescending(x => x.CreatedAt).Select(MapSignal).ToList(),
            addedToWatchlist,
            escalated);
    }

    public async Task<IReadOnlyList<EarlyWarningSignalDto>> GetSignalsAsync(int take, CancellationToken ct)
    {
        var items = await _dbContext.EarlyWarningSignals.AsNoTracking().ToListAsync(ct);
        return items
            .OrderByDescending(x => x.CreatedAt)
            .Take(Math.Clamp(take, 1, 500))
            .Select(MapSignal)
            .ToList();
    }

    public async Task<IReadOnlyList<WatchlistEntryDto>> GetWatchlistAsync(int take, CancellationToken ct)
    {
        var items = await _dbContext.WatchlistEntries.AsNoTracking().ToListAsync(ct);
        return items
            .OrderByDescending(x => x.CreatedAt)
            .Take(Math.Clamp(take, 1, 500))
            .Select(x => new WatchlistEntryDto(
                x.Id,
                x.RequestId,
                x.Status,
                x.Reason,
                x.EscalatedToHumanReview,
                x.CreatedAt))
            .ToList();
    }

    private async Task TryAddOpenBankingStressSignalAsync(
        CreditRequestEntity request,
        List<EarlyWarningSignalEntity> detected,
        CancellationToken ct)
    {
        var provider = _dataProviders.FirstOrDefault(p =>
            string.Equals(p.ProviderName, "Yapily-STUB", StringComparison.OrdinalIgnoreCase));
        if (provider is null)
            return;

        if (!provider.SupportedSegments.Contains(request.Segment, StringComparer.OrdinalIgnoreCase))
            return;

        var fetch = await provider.FetchAsync(
            new DataProviderFetchCommand(
                request.Id,
                request.Id.ToString("N"),
                request.Segment,
                request.ApplicantType),
            ct);

        if (!fetch.Success)
            return;

        if (fetch.Metrics.TryGetValue("income_stability_index", out var stability)
            && CompetitiveMonitoringPolicy.OpenBankingIncomeIndicatesStress((decimal)stability))
        {
            detected.Add(CreateSignal(request.Id, "OPEN_BANKING_STRESS", "MEDIUM",
                $"Indice de estabilidade de rendimento baixo ({stability:F2}).",
                new { stability }));
        }
    }

    private static EarlyWarningSignalEntity CreateSignal(
        Guid requestId,
        string signalType,
        string severity,
        string description,
        object evidence) =>
        new()
        {
            Id = Guid.NewGuid(),
            RequestId = requestId,
            SignalType = signalType,
            Severity = severity,
            Description = description,
            EvidenceJson = JsonSerializer.Serialize(evidence),
            CreatedAt = DateTimeOffset.UtcNow
        };

    private async Task<bool> EscalateToHumanReviewAsync(Guid requestId, string reason, CancellationToken ct)
    {
        var requestEntity = await _dbContext.CreditRequests.FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (requestEntity is not null)
        {
            requestEntity.Status = CreditRequestStatus.HumanReview.ToString().ToUpperInvariant();
            requestEntity.ConcurrencyVersion++;
        }

        var existingCase = await _dbContext.HumanReviewCases.FirstOrDefaultAsync(x => x.RequestId == requestId, ct);
        if (existingCase is null)
        {
            _dbContext.HumanReviewCases.Add(new HumanReviewCaseEntity
            {
                RequestId = requestId,
                ScorePoints = 0,
                RiskClass = "EWI",
                Recommendation = reason,
                Reviewer = "ewi@creditai.local",
                CreatedAt = DateTimeOffset.UtcNow,
                ConcurrencyVersion = 0
            });
        }
        else
        {
            existingCase.RiskClass = "EWI";
            existingCase.Recommendation = reason;
            existingCase.ConcurrencyVersion++;
        }

        await AppendAuditLogAsync("EWI_ESCALATED_HUMAN_REVIEW", requestId, new { requestId, reason }, ct);
        return true;
    }

    private Task AppendAuditLogAsync(string eventType, Guid entityId, object payload, CancellationToken ct) =>
        AuditLogChainHelper.AppendAsync(
            _dbContext,
            eventType,
            "CreditRequest",
            entityId,
            JsonSerializer.Serialize(payload),
            ct);

    private static EarlyWarningSignalDto MapSignal(EarlyWarningSignalEntity entity) =>
        new(entity.Id, entity.RequestId, entity.SignalType, entity.Severity, entity.Description, entity.CreatedAt);
}
