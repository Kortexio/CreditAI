using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface IModelDriftMonitor
{
    Task<ModelDriftEvaluationResult> RecordAndEvaluateAsync(ModelDriftEvaluationCommand command, CancellationToken ct);

    Task<IReadOnlyList<ModelDriftAlertDto>> GetAlertsAsync(ApplicantSegment? segment, int take, CancellationToken ct);
}

public sealed record ModelDriftEvaluationCommand(
    Guid RequestId,
    ApplicantSegment Segment,
    FeatureVector Features,
    ScoreResult PrimaryScore,
    ScoreResult ChallengerScore
);

public sealed record ModelDriftEvaluationResult(
    double PsiScore,
    double PdDivergence,
    bool PsiAlertTriggered,
    bool PdDivergenceAlertTriggered,
    bool RequiresHumanReview,
    IReadOnlyDictionary<string, double> FeaturePsi
);

public sealed record ModelDriftAlertDto(
    Guid Id,
    Guid RequestId,
    ApplicantSegment Segment,
    double PsiScore,
    double PdDivergence,
    string AlertLevel,
    string ModelVersion,
    string? ChallengerVersion,
    DateTimeOffset CreatedAt
);
