using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Regulatory;

public sealed class CirbeExportService : ICirbeExportService
{
    private readonly CreditAiDbContext _dbContext;

    public CirbeExportService(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CirbeExportDto> BuildExportAsync(CirbeExportQuery query, CancellationToken ct)
    {
        var to = query.To ?? DateTimeOffset.UtcNow;
        var from = query.From ?? to.AddDays(-30);

        var decisions = (await _dbContext.CreditDecisions.AsNoTracking().ToListAsync(ct))
            .Where(x => x.DecidedAt >= from && x.DecidedAt <= to
                        && string.Equals(x.Decision, "APPROVED", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var requestIds = decisions.Select(x => x.RequestId).ToHashSet();
        var requests = await _dbContext.CreditRequests.AsNoTracking()
            .Where(x => requestIds.Contains(x.Id))
            .ToListAsync(ct);

        if (query.TenantId.HasValue && query.TenantId.Value != Guid.Empty)
            requests = requests.Where(x => x.TenantId == query.TenantId.Value).ToList();

        var scores = (await _dbContext.CreditScores.AsNoTracking()
            .Where(x => requestIds.Contains(x.RequestId))
            .ToListAsync(ct))
            .GroupBy(x => x.RequestId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).First());

        var proposals = (await _dbContext.CreditProposals.AsNoTracking()
            .Where(x => requestIds.Contains(x.RequestId))
            .ToListAsync(ct))
            .GroupBy(x => x.RequestId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.GeneratedAt).First());

        var records = new List<CirbeExposureRecordDto>();
        foreach (var req in requests)
        {
            var decision = decisions.First(x => x.RequestId == req.Id);
            scores.TryGetValue(req.Id, out var score);
            proposals.TryGetValue(req.Id, out var proposal);
            var exposure = proposal?.LimitSuggested ?? req.AmountRequested;

            records.Add(new CirbeExposureRecordDto(
                req.Id.ToString("N")[..16],
                req.Segment,
                exposure,
                "EUR",
                score?.RiskClass ?? "UNKNOWN",
                decision.DecidedAt,
                CompetitiveMonitoringPolicy.CirbeInstitutionCode));
        }

        var export = new CirbeExportDto(
            DateTimeOffset.UtcNow,
            CompetitiveMonitoringPolicy.CirbeFormatVersion,
            records.Count,
            records);

        await AuditLogChainHelper.AppendAsync(
            _dbContext,
            CompetitiveMonitoringPolicy.AuditCirbeExportBuilt,
            "CirbeExport",
            Guid.Empty,
            JsonSerializer.Serialize(new
            {
                export.FormatVersion,
                export.RecordCount,
                from,
                to,
                query.TenantId
            }),
            ct);
        await _dbContext.SaveChangesAsync(ct);

        return export;
    }
}
