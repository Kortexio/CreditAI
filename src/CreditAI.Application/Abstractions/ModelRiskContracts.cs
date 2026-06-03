using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public sealed record ModelMetricsDto(
    double Auc,
    double Gini,
    double Ks,
    double Brier,
    double Psi
);

public sealed record RegisterModelDraftCommand(
    ApplicantSegment Segment,
    string ModelVersion,
    string ValidationSummary,
    string CreatedBy,
    string ModelCardUri,
    ModelMetricsDto Metrics,
    bool FairnessPassed,
    string IndependentValidatedBy
);

public sealed record ModelRegistryEntryDto(
    Guid Id,
    ApplicantSegment Segment,
    string ModelVersion,
    string Status,
    string ValidationSummary,
    string? ApprovalNotes,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    string? ModelCardUri,
    ModelMetricsDto? Metrics,
    bool FairnessPassed,
    string? IndependentValidatedBy
);

public sealed record RunModelBacktestCommand(Guid ModelRegistryId, string RunBy);

public sealed record ModelBacktestReportDto(
    Guid Id,
    Guid ModelRegistryId,
    string ModelVersion,
    string Segment,
    double Auc,
    double Gini,
    double Brier,
    double ObservedDefaultRate,
    double PredictedDefaultRate,
    bool Pass,
    string RunBy,
    DateTimeOffset RunAt
);

public sealed record ApplicantExplanationDto(
    Guid Id,
    Guid RequestId,
    Guid DecisionId,
    string FinalDecision,
    IReadOnlyList<ExplanationFactorDto> MainFactors,
    string RightToContest,
    DateTimeOffset? DeliveredAt
);

public sealed record ExplanationFactorDto(string Code, string Description, double Weight);
