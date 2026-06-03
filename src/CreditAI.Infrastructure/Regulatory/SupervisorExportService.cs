using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Regulatory;

public sealed class SupervisorExportService : ISupervisorExportService
{
    private readonly CreditAiDbContext _dbContext;

    public SupervisorExportService(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SupervisorExportDto> BuildExportAsync(SupervisorExportQuery query, CancellationToken ct)
    {
        var to = query.To ?? DateTimeOffset.UtcNow;
        var from = query.From ?? to.AddDays(-30);
        var max = Math.Clamp(query.MaxDecisions, 1, 2000);

        var decisions = (await _dbContext.CreditDecisions.AsNoTracking().ToListAsync(ct))
            .Where(x => x.DecidedAt >= from && x.DecidedAt <= to)
            .OrderByDescending(x => x.DecidedAt)
            .Take(max)
            .ToList();

        var requestIds = decisions.Select(x => x.RequestId).ToHashSet();
        var requests = await _dbContext.CreditRequests.AsNoTracking()
            .Where(x => requestIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        var scores = (await _dbContext.CreditScores.AsNoTracking()
            .Where(x => requestIds.Contains(x.RequestId))
            .ToListAsync(ct))
            .GroupBy(x => x.RequestId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First());

        var solvencies = (await _dbContext.SolvencyAssessments.AsNoTracking()
            .Where(x => requestIds.Contains(x.RequestId))
            .ToListAsync(ct))
            .GroupBy(x => x.RequestId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First());

        var summaries = decisions.Select(d =>
        {
            requests.TryGetValue(d.RequestId, out var req);
            scores.TryGetValue(d.RequestId, out var score);
            solvencies.TryGetValue(d.RequestId, out var solvency);
            return new SupervisorDecisionSummaryDto(
                d.RequestId,
                req?.Segment ?? "UNKNOWN",
                d.Decision,
                score?.RiskClass ?? "UNKNOWN",
                d.ModelVersion,
                solvency?.Dsti,
                solvency?.StressPass,
                d.DecidedAt);
        }).ToList();

        var ewiCount = await _dbContext.EarlyWarningSignals.AsNoTracking()
            .CountAsync(x => x.CreatedAt >= from && x.CreatedAt <= to, ct);

        var watchlistActive = await _dbContext.WatchlistEntries.AsNoTracking()
            .CountAsync(x => x.Status == "ACTIVE", ct);

        var driftCount = await _dbContext.ModelDriftAlerts.AsNoTracking()
            .CountAsync(x => x.CreatedAt >= from && x.CreatedAt <= to, ct);

        var amlHits = await _dbContext.AmlCases.AsNoTracking()
            .CountAsync(x => x.SanctionsHit && x.CreatedAt >= from && x.CreatedAt <= to, ct);

        var export = new SupervisorExportDto(
            DateTimeOffset.UtcNow,
            from,
            to,
            summaries.Count,
            ewiCount,
            watchlistActive,
            driftCount,
            amlHits,
            summaries);

        await AuditLogChainHelper.AppendAsync(
            _dbContext,
            CompetitiveMonitoringPolicy.AuditSupervisorExportBuilt,
            "SupervisorExport",
            Guid.Empty,
            JsonSerializer.Serialize(new
            {
                export.DecisionsCount,
                export.EarlyWarningSignalsCount,
                export.WatchlistActiveCount,
                from,
                to
            }),
            ct);
        await _dbContext.SaveChangesAsync(ct);

        return export;
    }
}
