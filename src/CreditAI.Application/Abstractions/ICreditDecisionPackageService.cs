using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface ICreditDecisionPackageService
{
    Task<CreditPackagePersistResult> PersistScoreAndProposalAsync(PersistCreditPackageCommand command, CancellationToken ct);

    Task<CreditProcessPackageDto?> GetProcessPackageAsync(Guid requestId, CancellationToken ct);

    Task<CreditFinalDecisionDto> FinalizeDecisionAsync(FinalizeCreditDecisionCommand command, CancellationToken ct);
}

public sealed record PersistCreditPackageCommand(
    Guid RequestId,
    ScoreResult Score,
    string OutputModelVersion,
    CreditProposal Proposal,
    string Narrative,
    bool NarrativeGrounded,
    string? LlmModelVersion,
    string AiRecommendation,
    string? ChallengerModelVersion = null,
    double? ChallengerPd12m = null
);

public sealed record CreditPackagePersistResult(
    Guid RequestId,
    Guid ScoreId,
    Guid ProposalId,
    string ProcessStatus,
    string AiRecommendation
);

public sealed record FinalizeCreditDecisionCommand(
    Guid RequestId,
    string DecidedBy,
    string Decision,
    string Justification,
    int ReviewDurationMs,
    bool OverrideFlag,
    bool UseAiRecommendationWhenAligned,
    /// <summary>Indica que a finalização decorre de <see cref="IHumanReviewService"/> (revisão significativa).</summary>
    bool HumanReviewCompleted = false);

public sealed record CreditProcessPackageDto(
    Guid RequestId,
    string RequestStatus,
    string ProcessPhase,
    Guid? ScoreId,
    int? ScorePoints,
    string? RiskClass,
    string? ModelVersion,
    Guid? ProposalId,
    decimal? LimitSuggested,
    int? TermMonths,
    int? RateSpreadBps,
    string? AiRecommendation,
    string? NarrativeDossier,
    bool? NarrativeGrounded,
    Guid? FinalDecisionId,
    string? FinalDecision,
    string? FinalJustification,
    bool? OverrideFlag,
    DateTimeOffset? DecidedAt,
    Guid? ExplanationId,
    bool? ExplanationDelivered,
    string? RightToContest
);

public sealed record CreditFinalDecisionDto(
    Guid RequestId,
    Guid DecisionId,
    Guid ProposalId,
    string Decision,
    string AiRecommendation,
    bool OverrideFlag,
    Guid ExplanationId,
    DateTimeOffset DecidedAt
);
