using System.Globalization;
using System.Text.RegularExpressions;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Narrative;

public sealed partial class NumericNarrativeGroundingChecker : INarrativeGroundingChecker
{
    public bool IsGrounded(string narrative, ScoreResult score, CreditProposal proposal)
    {
        if (string.IsNullOrWhiteSpace(narrative))
            return false;

        var allowed = BuildAllowedNumbers(score, proposal);
        foreach (var token in ExtractNumericTokens(narrative))
        {
            if (token is 0 or 1)
                continue;

            if (!allowed.Any(a => NumbersMatch(a, token)))
                return false;
        }

        return true;
    }

    private static HashSet<double> BuildAllowedNumbers(ScoreResult score, CreditProposal proposal)
    {
        var allowed = new HashSet<double>
        {
            score.ScorePoints,
            Math.Round(score.Pd12m * 100, 2),
            Math.Round(score.Pd12m, 4),
            (double)proposal.SuggestedLimit,
            proposal.TermMonths,
            proposal.RateSpreadBps
        };

        foreach (var reason in score.ReasonCodes)
        {
            allowed.Add(Math.Round(reason.Weight, 2));
            allowed.Add(Math.Abs(Math.Round(reason.Weight, 2)));
        }

        foreach (var shap in score.Shap.Values)
        {
            allowed.Add(Math.Round(shap, 2));
            allowed.Add(Math.Abs(Math.Round(shap, 2)));
        }

        return allowed;
    }

    private static IEnumerable<double> ExtractNumericTokens(string narrative)
    {
        foreach (Match match in NumericTokenRegex().Matches(narrative))
        {
            var raw = match.Value.Replace(',', '.');
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                yield return Math.Round(value, 4);
        }
    }

    private static bool NumbersMatch(double allowed, double found) =>
        Math.Abs(allowed - found) <= 0.01
        || Math.Abs(Math.Abs(allowed) - Math.Abs(found)) <= 0.01;

    [GeneratedRegex(@"\d+(?:[.,]\d+)?")]
    private static partial Regex NumericTokenRegex();
}
