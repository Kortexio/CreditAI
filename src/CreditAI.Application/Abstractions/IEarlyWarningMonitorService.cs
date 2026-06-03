namespace CreditAI.Application.Abstractions;

public interface IEarlyWarningMonitorService
{
    Task<EarlyWarningEvaluationResult> EvaluatePostConcessionAsync(Guid requestId, CancellationToken ct);

    Task<IReadOnlyList<EarlyWarningSignalDto>> GetSignalsAsync(int take, CancellationToken ct);

    Task<IReadOnlyList<WatchlistEntryDto>> GetWatchlistAsync(int take, CancellationToken ct);
}

public static class EarlyWarningMarkers
{
    public const string PaymentDelay30 = "EWI-DPD-30";
    public const string OpenBankingStress = "EWI-OPENBANK-STRESS";
    public const string DstiDeterioration = "EWI-DSTI-RISE";
}

public sealed record EarlyWarningEvaluationResult(
    Guid RequestId,
    IReadOnlyList<EarlyWarningSignalDto> Signals,
    bool AddedToWatchlist,
    bool EscalatedToHumanReview
);

public sealed record EarlyWarningSignalDto(
    Guid Id,
    Guid RequestId,
    string SignalType,
    string Severity,
    string Description,
    DateTimeOffset DetectedAt
);

public sealed record WatchlistEntryDto(
    Guid Id,
    Guid RequestId,
    string Status,
    string Reason,
    bool EscalatedToHumanReview,
    DateTimeOffset CreatedAt
);
