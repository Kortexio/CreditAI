namespace CreditAI.Application.Abstractions;

public interface IRiskDashboardService
{
    Task<RiskDashboardKpisDto> GetKpisAsync(Guid? tenantId, CancellationToken ct);
}

public sealed record RiskDashboardKpisDto(
    int ActiveRequests,
    int HumanReviewQueue,
    int ApprovedToday,
    int AmlEscalations,
    decimal ApprovalRatePercent,
    int WatchlistActive,
    int DriftAlertsLast7Days,
    int EwiSignalsLast7Days
);
