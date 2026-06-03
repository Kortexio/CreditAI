using System.Text.Json;
using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Intake;

internal static class CreditRequestConsentSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string ToJson(CreditRequestConsents consents) =>
        JsonSerializer.Serialize(consents, JsonOptions);

    public static CreditRequestConsents FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new CreditRequestConsents(true, true, false);

        try
        {
            return JsonSerializer.Deserialize<CreditRequestConsents>(json, JsonOptions)
                ?? new CreditRequestConsents(true, true, false);
        }
        catch
        {
            return new CreditRequestConsents(true, true, false);
        }
    }

    public static void ValidateRequired(CreditRequestConsents consents)
    {
        if (!consents.CreditAssessment)
            throw new InvalidOperationException("Consentimento de avaliação de crédito (Art. 6(1)(b)) é obrigatório.");

        if (!consents.RegulatoryCompliance)
            throw new InvalidOperationException("Consentimento/base legal para obrigações regulatórias (Art. 6(1)(c)) é obrigatório.");
    }
}
