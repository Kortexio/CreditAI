namespace CreditAI.Application.Abstractions;

public interface ICreditDossierService
{
    Task<CreditDossierDto?> GetDossierAsync(Guid requestId, CancellationToken ct);
}

public sealed record CreditDossierDto(
    Guid RequestId,
    CreditRequestDto Request,
    CreditProcessPackageDto? Package,
    CreditScoreDetailDto? Score,
    ApplicantExplanationDto? Explanation,
    SolvencyAssessmentDto? Solvency,
    AmlCaseDto? AmlCase,
    IReadOnlyList<PipelineStepDto> PipelineSteps,
    IReadOnlyList<AgentData> CollectionAgents);

public sealed record CreditScoreDetailDto(
    Guid ScoreId,
    int ScorePoints,
    double Pd12m,
    string RiskClass,
    string ModelVersion,
    string FeatureSnapshotHash,
    IReadOnlyList<ReasonCodeDto> ReasonCodes,
    IReadOnlyDictionary<string, double> ShapValues,
    string? ChallengerVersion,
    double? ChallengerPd12m);

public sealed record ReasonCodeDto(string Code, string Description, double Impact);

public sealed record PipelineStepDto(
    string Step,
    string EventType,
    DateTimeOffset OccurredAt,
    string Summary);
