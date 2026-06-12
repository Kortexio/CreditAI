using CreditAI.Domain.Entities;

namespace CreditAI.Application.Compliance;

public static class ApplicantMarketCodes
{
    public static string ToCode(ApplicantMarket market) =>
        market == ApplicantMarket.Spain ? "ES" : "PT";

    public static ApplicantMarket FromCode(string? code) =>
        string.Equals(code, "ES", StringComparison.OrdinalIgnoreCase)
            ? ApplicantMarket.Spain
            : ApplicantMarket.Portugal;
}
