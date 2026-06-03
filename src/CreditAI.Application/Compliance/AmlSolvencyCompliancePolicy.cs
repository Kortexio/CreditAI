namespace CreditAI.Application.Compliance;

/// <summary>
/// Regras F3 — AML/CFT (Lei 83/2017) e solvabilidade (DL 133/2009).
/// </summary>
public static class AmlSolvencyCompliancePolicy
{
    public const decimal PepHighAmountThreshold = 50_000m;
    public const decimal MaxConsumerDsti = 0.50m;

    public static bool SanctionsBlockPipeline(bool sanctionsHit) => sanctionsHit;

    public static bool RequiresEnhancedDueDiligence(bool pepFlag, string riskRating) =>
        pepFlag || string.Equals(riskRating, "HIGH", StringComparison.OrdinalIgnoreCase);

    public static bool ConsumerRequiresSolvencyAssessment(string applicantType, string segment) =>
        string.Equals(applicantType, "Natural", StringComparison.OrdinalIgnoreCase)
        && string.Equals(segment, "Consumer", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> BuildDocumentedRiskFactors(
        bool sanctionsHit,
        bool pepFlag,
        string riskRating,
        decimal amountRequested)
    {
        var factors = new List<string>();
        if (sanctionsHit)
            factors.Add("Match positivo em listas de sancoes (bloqueante).");
        if (pepFlag)
            factors.Add("Cliente identificado como PEP — EDD obrigatoria.");
        if (amountRequested >= PepHighAmountThreshold)
            factors.Add($"Montante >= {PepHighAmountThreshold:N0} EUR — revisao reforcada.");
        if (string.Equals(riskRating, "HIGH", StringComparison.OrdinalIgnoreCase))
            factors.Add("Risk rating AML HIGH.");
        if (factors.Count == 0)
            factors.Add("Sem fatores de elevacao AML; rating LOW/MEDIUM.");
        return factors;
    }

    public static string ResolveRiskRating(bool sanctionsHit, bool pepFlag, decimal amountRequested)
    {
        if (sanctionsHit)
            return "HIGH";

        if (pepFlag && amountRequested >= PepHighAmountThreshold)
            return "HIGH";

        if (pepFlag)
            return "MEDIUM";

        return "LOW";
    }
}
