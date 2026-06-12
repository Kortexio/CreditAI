using CreditAI.Domain.Entities;

namespace CreditAI.Application.Compliance;

public static class ManualDataSources
{
    public const string Crc = "CRC";
    public const string WorldCheck = "WorldCheck";
    public const string Yapily = "Yapily";
    public const string Orbis = "Orbis";
    public const string Sabi = "Sabi";
    public const string Ies = "Ies";
    public const string Creditsafe = "Creditsafe";
    public const string Cirbe = "CIRBE";
    public const string MoodysEdf = "MoodysEdf";
    public const string Esg = "Esg";
    public const string Citius = "Citius";
}

public static class ManualDataEntryPolicy
{
    public static string NormalizeSourceKey(string providerName)
    {
        if (providerName.Contains("Yapily", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Yapily;
        if (providerName.Contains("Orbis", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Orbis;
        if (providerName.Contains("SABI", StringComparison.OrdinalIgnoreCase)
            || providerName.Contains("Sabi", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Sabi;
        if (providerName.Contains("IES", StringComparison.OrdinalIgnoreCase)
            || providerName.Contains("Ies", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Ies;
        if (providerName.Contains("Creditsafe", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Creditsafe;
        if (providerName.Contains("World", StringComparison.OrdinalIgnoreCase)
            || providerName.StartsWith("WC-", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.WorldCheck;
        if (providerName.Contains("CRC", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Crc;
        if (providerName.Contains("CIRBE", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Cirbe;
        if (providerName.Contains("Moody", StringComparison.OrdinalIgnoreCase)
            || providerName.Contains("EDF", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.MoodysEdf;
        if (providerName.Contains("ESG", StringComparison.OrdinalIgnoreCase)
            || providerName.Contains("Sustainalytics", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Esg;
        if (providerName.Contains("Citius", StringComparison.OrdinalIgnoreCase))
            return ManualDataSources.Citius;

        return providerName;
    }

    public static IReadOnlyList<string> ApplicableSources(ApplicantSegment segment, ApplicantMarket market = ApplicantMarket.Portugal)
    {
        var regulatory = IberianMarketPolicy.RegulatorySourceKey(market);
        return segment switch
        {
            ApplicantSegment.Consumer =>
            [
                regulatory,
                ManualDataSources.WorldCheck,
                ManualDataSources.Yapily
            ],
            ApplicantSegment.Sme =>
            [
                regulatory,
                ManualDataSources.WorldCheck,
                ManualDataSources.Yapily,
                ManualDataSources.Orbis,
                ManualDataSources.Sabi,
                ManualDataSources.Ies,
                ManualDataSources.Creditsafe,
                ManualDataSources.MoodysEdf,
                ManualDataSources.Esg,
                ManualDataSources.Citius
            ],
            ApplicantSegment.Corporate =>
            [
                regulatory,
                ManualDataSources.WorldCheck,
                ManualDataSources.Orbis,
                ManualDataSources.Sabi,
                ManualDataSources.Ies,
                ManualDataSources.Creditsafe,
                ManualDataSources.MoodysEdf,
                ManualDataSources.Esg,
                ManualDataSources.Citius
            ],
            _ => [regulatory, ManualDataSources.WorldCheck]
        };
    }

    public static IReadOnlyList<ManualDataFieldDefinition> FieldDefinitions(string sourceKey) =>
        sourceKey switch
        {
            ManualDataSources.Crc or ManualDataSources.Cirbe =>
            [
                new("has_active_incidents", "Incidents activos (central de risco)", "boolean", true),
                new("active_contracts", "Contratos activos (central de risco)", "number", true)
            ],
            ManualDataSources.WorldCheck =>
            [
                new("sanctions_hit", "Match sanções", "boolean", true),
                new("pep_flag", "PEP identificado", "boolean", true)
            ],
            ManualDataSources.Yapily =>
            [
                new("monthly_net_income", "Rendimento líquido mensal (EUR)", "number", true),
                new("income_stability_index", "Índice estabilidade rendimento (0-1)", "number", true),
                new("avg_balance_90d", "Saldo médio 90 dias (EUR)", "number", false)
            ],
            ManualDataSources.Orbis =>
            [
                new("turnover_meur", "Volume negócios (M EUR)", "number", true),
                new("ebitda_margin", "Margem EBITDA (0-1)", "number", true)
            ],
            ManualDataSources.Sabi =>
            [
                new("net_worth_ratio", "Rácio património líquido", "number", true),
                new("current_ratio", "Rácio corrente", "number", true)
            ],
            ManualDataSources.Ies =>
            [
                new("ies_revenue_index", "Índice receita IES", "number", true)
            ],
            ManualDataSources.Creditsafe =>
            [
                new("credit_limit_suggestion_keur", "Limite sugerido (k EUR)", "number", true)
            ],
            ManualDataSources.MoodysEdf =>
            [
                new("probability_of_default", "Probabilidade de default (EDF)", "number", true),
                new("lgd_estimate", "LGD estimada (0-1)", "number", true)
            ],
            ManualDataSources.Esg =>
            [
                new("esg_risk_score", "Score risco ESG (0-1)", "number", true),
                new("climate_risk_score", "Risco climático (0-1)", "number", false)
            ],
            ManualDataSources.Citius =>
            [
                new("insolvency_proceedings_count", "Processos de insolvência ativos", "number", true),
                new("active_enforcement_count", "Execuções ativas", "number", true),
                new("total_debt_amount_eur", "Montante total em dívida (EUR)", "number", false),
                new("has_criminal_records", "Registos criminais", "boolean", false)
            ],
            _ => []
        };

    public static string? ClassifyProviderFetch(bool success, IReadOnlyDictionary<string, double> metrics, string sourceKey)
    {
        if (!success)
            return "Failed";

        if (metrics.Count == 0)
            return "Empty";

        var required = FieldDefinitions(sourceKey).Where(x => x.Required).Select(x => x.Key).ToList();
        if (required.Count == 0)
            return null;

        if (required.Any(key => !metrics.ContainsKey(key)))
            return "Incomplete";

        return null;
    }

    public static bool WorldCheckApiFailed(string providerReference) =>
        providerReference.StartsWith("WC-ERR", StringComparison.OrdinalIgnoreCase);

    public static bool IsFormEnabled(string? outcomeReason, bool hasManualSubmission) =>
        outcomeReason is not null && !hasManualSubmission;
}

public sealed record ManualDataFieldDefinition(
    string Key,
    string Label,
    string DataType,
    bool Required);
