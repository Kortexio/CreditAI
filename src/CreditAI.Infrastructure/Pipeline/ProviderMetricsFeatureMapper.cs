using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Pipeline;

internal static class ProviderMetricsFeatureMapper
{
    public static void Apply(
        string sourceKey,
        IReadOnlyDictionary<string, double> metrics,
        Dictionary<string, double> featureValues,
        ApplicantSegment segment)
    {
        switch (sourceKey)
        {
            case ManualDataSources.Orbis:
                if (metrics.TryGetValue("ebitda_margin", out var ebitda))
                    featureValues["income_stability"] = Math.Clamp(
                        (featureValues.GetValueOrDefault("income_stability", 0.7) + Math.Clamp(ebitda, 0, 0.4)) / 2.0,
                        0.35,
                        0.95);
                if (metrics.TryGetValue("turnover_meur", out var turnover) && segment is ApplicantSegment.Sme or ApplicantSegment.Corporate)
                    featureValues["leverage_ratio"] = Math.Clamp(
                        featureValues.GetValueOrDefault("leverage_ratio", 0.4) - turnover * 0.01,
                        0.15,
                        0.95);
                break;

            case ManualDataSources.Sabi:
                if (metrics.TryGetValue("current_ratio", out var current) && segment is ApplicantSegment.Sme or ApplicantSegment.Corporate)
                    featureValues["leverage_ratio"] = Math.Clamp(
                        featureValues.GetValueOrDefault("leverage_ratio", 0.4) - current * 0.05,
                        0.15,
                        0.95);
                if (metrics.TryGetValue("net_worth_ratio", out var netWorth))
                    featureValues["debt_ratio"] = Math.Clamp(
                        featureValues.GetValueOrDefault("debt_ratio", 0.45) - netWorth * 0.1,
                        0.1,
                        0.9);
                break;

            case ManualDataSources.MoodysEdf:
                if (metrics.TryGetValue("probability_of_default", out var edfPd))
                    featureValues["moodys_edf_pd"] = Math.Clamp(edfPd, 0.01, 0.8);
                if (metrics.TryGetValue("lgd_estimate", out var lgd))
                    featureValues["moodys_lgd"] = Math.Clamp(lgd, 0.1, 0.9);
                break;

            case ManualDataSources.Esg:
                if (metrics.TryGetValue("esg_risk_score", out var esg) && segment is ApplicantSegment.Sme or ApplicantSegment.Corporate)
                    featureValues["sector_risk"] = Math.Clamp(
                        Math.Max(featureValues.GetValueOrDefault("sector_risk", 0.3), esg * 0.85),
                        0.15,
                        0.9);
                if (metrics.TryGetValue("climate_risk_score", out var climate) && segment is ApplicantSegment.Sme or ApplicantSegment.Corporate)
                    featureValues["sector_risk"] = Math.Clamp(
                        (featureValues.GetValueOrDefault("sector_risk", 0.3) + climate * 0.4) / 1.2,
                        0.15,
                        0.9);
                break;
        }
    }
}
