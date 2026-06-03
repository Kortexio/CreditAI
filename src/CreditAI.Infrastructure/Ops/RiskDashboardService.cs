using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Ops;

public sealed class RiskDashboardService : IRiskDashboardService
{
    private readonly CreditAiDbContext _dbContext;

    public RiskDashboardService(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RiskDashboardKpisDto> GetKpisAsync(Guid? tenantId, CancellationToken ct)
    {
        var requests = await _dbContext.CreditRequests.AsNoTracking().ToListAsync(ct);
        if (tenantId.HasValue && tenantId.Value != Guid.Empty)
            requests = requests.Where(x => x.TenantId == tenantId.Value).ToList();

        var requestIds = requests.Select(x => x.Id).ToHashSet();
        var today = DateTimeOffset.UtcNow.Date;

        var humanReview = requests.Count(x =>
            string.Equals(x.Status, CreditRequestStatus.HumanReview.ToString(), StringComparison.OrdinalIgnoreCase));

        var active = requests.Count(x =>
            !string.Equals(x.Status, CreditRequestStatus.Decided.ToString(), StringComparison.OrdinalIgnoreCase));

        var decisions = await _dbContext.CreditDecisions.AsNoTracking().ToListAsync(ct);
        decisions = decisions.Where(x => requestIds.Contains(x.RequestId)).ToList();

        var approvedToday = decisions.Count(x =>
            x.DecidedAt.UtcDateTime.Date == today
            && string.Equals(x.Decision, "APPROVED", StringComparison.OrdinalIgnoreCase));

        var decidedToday = decisions.Count(x => x.DecidedAt.UtcDateTime.Date == today);
        var approvalRate = decidedToday == 0 ? 0m : Math.Round(100m * approvedToday / decidedToday, 1);

        var amlEscalations = await _dbContext.AmlCases.AsNoTracking()
            .CountAsync(x => requestIds.Contains(x.RequestId) && (x.SanctionsHit || x.PepFlag), ct);

        var watchlist = await _dbContext.WatchlistEntries.AsNoTracking()
            .CountAsync(x => x.Status == "ACTIVE" && requestIds.Contains(x.RequestId), ct);

        var weekAgo = DateTimeOffset.UtcNow.AddDays(-7);
        var drift = await _dbContext.ModelDriftAlerts.AsNoTracking()
            .CountAsync(x => x.CreatedAt >= weekAgo && requestIds.Contains(x.RequestId), ct);

        var ewi = await _dbContext.EarlyWarningSignals.AsNoTracking()
            .CountAsync(x => x.CreatedAt >= weekAgo && requestIds.Contains(x.RequestId), ct);

        return new RiskDashboardKpisDto(
            active,
            humanReview,
            approvedToday,
            amlEscalations,
            approvalRate,
            watchlist,
            drift,
            ewi);
    }
}
