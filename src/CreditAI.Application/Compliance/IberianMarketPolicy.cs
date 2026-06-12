using CreditAI.Domain.Entities;

namespace CreditAI.Application.Compliance;

public static class IberianMarketPolicy
{
    public static ApplicantMarket ResolveMarket(ApplicantMarket? explicitMarket, string? subjectTaxId)
    {
        if (explicitMarket.HasValue)
            return explicitMarket.Value;

        if (string.IsNullOrWhiteSpace(subjectTaxId))
            return ApplicantMarket.Portugal;

        var normalized = subjectTaxId.Trim().ToUpperInvariant().Replace(" ", "", StringComparison.Ordinal);
        if (LooksLikeSpanishTaxId(normalized))
            return ApplicantMarket.Spain;

        return ApplicantMarket.Portugal;
    }

    public static string RegulatorySourceKey(ApplicantMarket market) =>
        market == ApplicantMarket.Spain
            ? ManualDataSources.Cirbe
            : ManualDataSources.Crc;

    private static bool LooksLikeSpanishTaxId(string normalized)
    {
        if (normalized.Length is < 9 or > 12)
            return false;

        if (normalized.StartsWith("ES", StringComparison.Ordinal))
            normalized = normalized[2..];

        return normalized.All(char.IsLetterOrDigit)
            && normalized.Any(char.IsLetter)
            && normalized.Any(char.IsDigit);
    }
}
