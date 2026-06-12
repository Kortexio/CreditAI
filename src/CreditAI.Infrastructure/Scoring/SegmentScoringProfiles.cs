using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Scoring;

internal static class SegmentScoringProfiles
{
    public static ScoreResult Score(ScoringRequest request, bool challenger)
    {
        var features = request.Features;
        var debtRatio = features.Values.TryGetValue("debt_ratio", out var d) ? d : 0.45;
        var incomeStability = features.Values.TryGetValue("income_stability", out var s) ? s : 0.7;
        var externalIncidents = features.Values.TryGetValue("external_incidents_12m", out var i) ? i : 0;
        var leverage = features.Values.TryGetValue("leverage_ratio", out var l) ? l : 0.4;
        var sectorRisk = features.Values.TryGetValue("sector_risk", out var sr) ? sr : 0.3;
        var moodysPd = features.Values.TryGetValue("moodys_edf_pd", out var mpd) ? mpd : 0.0;

        var (pdBase, debtW, incomeW, incidentW, leverageW, sectorW, thresholds, version, reasonPrefix) =
            request.Segment switch
            {
                ApplicantSegment.Sme => challenger
                    ? (0.022, 0.17, 0.11, 0.038, 0.09, 0.05, (0.06, 0.16, 0.28), SegmentModelVersions.SmeChallenger, "Challenger SME")
                    : (0.016, 0.14, 0.10, 0.032, 0.08, 0.04, (0.07, 0.17, 0.30), SegmentModelVersions.SmeProduction, "SME"),
                ApplicantSegment.Corporate => challenger
                    ? (0.028, 0.20, 0.09, 0.040, 0.12, 0.08, (0.05, 0.15, 0.27), SegmentModelVersions.CorporateChallenger, "Challenger Corporate")
                    : (0.020, 0.17, 0.08, 0.035, 0.11, 0.07, (0.06, 0.16, 0.29), SegmentModelVersions.CorporateProduction, "Corporate"),
                _ => challenger
                    ? (0.018, 0.19, 0.14, 0.042, 0.0, 0.0, (0.07, 0.17, 0.30), SegmentModelVersions.ConsumerChallenger, "Challenger")
                    : (0.012, 0.16, 0.12, 0.035, 0.0, 0.0, (0.08, 0.18, 0.32), SegmentModelVersions.ConsumerProduction, "Consumo")
            };

        var pd = Math.Clamp(
            pdBase
            + (debtRatio * debtW)
            + ((1 - incomeStability) * incomeW)
            + (externalIncidents * incidentW)
            + (leverage * leverageW)
            + (sectorRisk * sectorW)
            + (moodysPd * (request.Segment is ApplicantSegment.Sme or ApplicantSegment.Corporate ? 0.12 : 0.0)),
            0.01,
            challenger ? 0.80 : 0.75);

        var points = (int)Math.Round(1000 - (pd * 1000), MidpointRounding.AwayFromZero);

        var risk = pd switch
        {
            var x when x <= thresholds.Item1 => RiskClass.Low,
            var x when x <= thresholds.Item2 => RiskClass.Medium,
            var x when x <= thresholds.Item3 => RiskClass.High,
            _ => RiskClass.VeryHigh
        };

        var shap = new Dictionary<string, double>
        {
            ["debt_ratio"] = -Math.Round(debtRatio * (challenger ? 110 : 100), 2),
            ["income_stability"] = Math.Round(incomeStability * (challenger ? 75 : 80), 2),
            ["external_incidents_12m"] = -Math.Round(externalIncidents * (challenger ? 130 : 120), 2)
        };

        if (request.Segment is ApplicantSegment.Sme or ApplicantSegment.Corporate)
        {
            shap["leverage_ratio"] = -Math.Round(leverage * 90, 2);
            shap["sector_risk"] = -Math.Round(sectorRisk * 70, 2);
            if (moodysPd > 0)
                shap["moodys_edf_pd"] = -Math.Round(moodysPd * 140, 2);
        }

        var codePrefix = challenger ? "CH" : "RC";
        var reasons = shap
            .OrderBy(k => k.Value)
            .Take(3)
            .Select((k, idx) => new ReasonCode(
                $"{codePrefix}-{idx + 1:00}",
                $"{reasonPrefix}: impacto em {HumanizeFeatureLabel(k.Key)}",
                k.Value))
            .ToList();

        var outputVersion = challenger
            ? version
            : (request.ApprovedModelVersion ?? version);

        static string HumanizeFeatureLabel(string key) =>
            key.Replace("_12m", "_doze_meses", StringComparison.OrdinalIgnoreCase)
                .Replace("_", " ")
                .Replace("12", "doze", StringComparison.Ordinal);

        return new ScoreResult(
            points,
            pd,
            risk,
            reasons,
            shap,
            outputVersion,
            features.SnapshotHash);
    }
}
