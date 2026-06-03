namespace CreditAI.Domain.Entities;

public enum RiskClass
{
    Low,
    Medium,
    High,
    VeryHigh
}

public sealed record ReasonCode(string Code, string Description, double Weight);

public sealed record FeatureVector(IReadOnlyDictionary<string, double> Values)
{
    public string SnapshotHash { get; init; } = string.Empty;
}

public sealed record ScoreResult(
    int ScorePoints,
    double Pd12m,
    RiskClass RiskClass,
    IReadOnlyList<ReasonCode> ReasonCodes,
    IReadOnlyDictionary<string, double> Shap,
    string ModelVersion,
    string FeatureSnapshotHash
);

public sealed record CreditProposal(
    decimal SuggestedLimit,
    int TermMonths,
    int RateSpreadBps,
    string DecisionRecommendation
);
