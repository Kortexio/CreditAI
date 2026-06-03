namespace CreditAI.Application.Abstractions;

public interface ICreditDecisionPipeline
{
    Task<CreditDecisionSnapshot> BuildDecisionSnapshotAsync(Guid requestId, CancellationToken ct);
}

public sealed record CreditDecisionSnapshot(
    Guid RequestId,
    int ScorePoints,
    double Pd12m,
    string RiskClass,
    string ModelVersion,
    IReadOnlyList<string> MainReasons,
    string Narrative,
    bool NarrativeGrounded,
    string AmlRiskRating,
    bool AmlSanctionsClear,
    bool PepFlag,
    decimal? Dsti,
    decimal? Lti,
    bool? StressTestPassed,
    Guid? ScoreId,
    Guid? ProposalId,
    string AiRecommendation,
    string ProcessPhase,
    string? ChallengerModelVersion,
    double? ChallengerPd12m,
    double? PdDivergence,
    double? PsiScore,
    bool ModelDriftAlert
);
