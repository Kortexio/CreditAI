namespace CreditAI.Application.Abstractions;

public interface ISupervisorExportService
{
    Task<SupervisorExportDto> BuildExportAsync(SupervisorExportQuery query, CancellationToken ct);
}

public sealed record SupervisorExportQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    int MaxDecisions = 500
);

public sealed record SupervisorExportDto(
    DateTimeOffset GeneratedAt,
    DateTimeOffset PeriodFrom,
    DateTimeOffset PeriodTo,
    int DecisionsCount,
    int EarlyWarningSignalsCount,
    int WatchlistActiveCount,
    int ModelDriftAlertsCount,
    int AmlSanctionsHitsCount,
    IReadOnlyList<SupervisorDecisionSummaryDto> Decisions
);

public sealed record SupervisorDecisionSummaryDto(
    Guid RequestId,
    string Segment,
    string Decision,
    string RiskClass,
    string ModelVersion,
    decimal? Dsti,
    bool? StressPass,
    DateTimeOffset DecidedAt
);
