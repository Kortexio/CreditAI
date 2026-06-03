namespace CreditAI.Application.Abstractions;

public interface IHumanReviewService
{
    Task<HumanReviewQueueItemDto> EnqueueRequestAsync(EnqueueHumanReviewRequestCommand command, CancellationToken ct);
    Task<IReadOnlyList<HumanReviewQueueItemDto>> GetQueueAsync(CancellationToken ct);
    Task<IReadOnlyList<HumanReviewDecisionHistoryDto>> GetDecisionHistoryAsync(int take, CancellationToken ct);
    Task<HumanReviewDecisionDto> RegisterDecisionAsync(RegisterHumanReviewDecisionCommand command, CancellationToken ct);
    Task<IReadOnlyList<HumanReviewDecisionDto>> RegisterBatchDecisionsAsync(RegisterBatchHumanReviewDecisionCommand command, CancellationToken ct);
}

public sealed record HumanReviewQueueItemDto(
    Guid RequestId,
    int ScorePoints,
    string RiskClass,
    string Recommendation,
    string Reviewer,
    DateTimeOffset CreatedAt
);

public sealed record RegisterHumanReviewDecisionCommand(
    Guid RequestId,
    string Reviewer,
    string Decision,
    string Justification,
    int ReviewDurationMs,
    bool OverrideFlag
);

public sealed record EnqueueHumanReviewRequestCommand(
    Guid RequestId,
    string Reviewer
);

public sealed record RegisterBatchHumanReviewDecisionCommand(
    Guid BatchId,
    IReadOnlyList<Guid> RequestIds,
    string Decision,
    string Justification,
    int ReviewDurationMs,
    bool OverrideFlag
);

public sealed record HumanReviewDecisionDto(
    Guid RequestId,
    string Reviewer,
    string Decision,
    DateTimeOffset DecidedAt
);

public sealed record HumanReviewDecisionHistoryDto(
    Guid RequestId,
    string Reviewer,
    string Decision,
    string Justification,
    int ReviewDurationMs,
    bool OverrideFlag,
    DateTimeOffset DecidedAt
);
