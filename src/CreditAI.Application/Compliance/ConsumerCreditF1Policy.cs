using CreditAI.Domain.Entities;

namespace CreditAI.Application.Compliance;

/// <summary>
/// Regras F1 — Art. 22 RGPD e escalonamento para crédito ao consumo (pessoa singular).
/// </summary>
public static class ConsumerCreditF1Policy
{
    public static bool IsConsumerNatural(ApplicantType applicantType, ApplicantSegment segment) =>
        applicantType == ApplicantType.Natural && segment == ApplicantSegment.Consumer;

    public static bool IsPotentiallyAdverseRecommendation(string? recommendation)
    {
        if (string.IsNullOrWhiteSpace(recommendation))
            return false;

        var normalized = recommendation.Trim().ToUpperInvariant();
        return normalized is "CONDITIONAL" or "CONDICIONAL" or "REFUSED" or "RECUSADO" or "DENIED";
    }

    public static bool IsElevatedRiskClass(string? riskClass)
    {
        if (string.IsNullOrWhiteSpace(riskClass))
            return false;

        var normalized = riskClass.Trim().ToUpperInvariant();
        return normalized is "HIGH" or "VERYHIGH" or "VERY_HIGH";
    }

    public static bool ExceedsRiskAppetite(double pd12m, double maxPd12m) => pd12m > maxPd12m;

    public static bool RequiresMandatoryHumanReview(
        ApplicantType applicantType,
        ApplicantSegment segment,
        string? recommendationOrDecision,
        double? pd12m,
        string? riskClass,
        double maxPd12m)
    {
        if (!IsConsumerNatural(applicantType, segment))
            return false;

        if (IsPotentiallyAdverseRecommendation(recommendationOrDecision))
            return true;

        if (pd12m.HasValue && ExceedsRiskAppetite(pd12m.Value, maxPd12m))
            return true;

        if (IsElevatedRiskClass(riskClass))
            return true;

        return false;
    }
}
