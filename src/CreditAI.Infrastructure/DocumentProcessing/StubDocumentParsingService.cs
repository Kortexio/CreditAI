using System.Globalization;
using System.Text.RegularExpressions;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;

namespace CreditAI.Infrastructure.DocumentProcessing;

/// <summary>
/// Implementação stub de parsing de documentos para testes/desenvolvimento.
/// Extrai campos simulados com base em palavras-chave no texto.
/// </summary>
public sealed class StubDocumentParsingService : IDocumentParsingService
{
    public Task<DocumentParsingResult> ParseAsync(
        string extractedText,
        string sourceKey,
        string segment,
        CancellationToken ct)
    {
        sourceKey = ManualDataEntryPolicy.NormalizeSourceKey(sourceKey);

        if (string.IsNullOrWhiteSpace(extractedText))
        {
            return Task.FromResult(new DocumentParsingResult(
                Success: false, 
                SourceKey: sourceKey, 
                ExtractedFields: new Dictionary<string, string>(), 
                ErrorMessage: "Texto vazio para parsing"));
        }

        var fields = ExtractFieldsBasedOnKeywords(extractedText, sourceKey);
        var confidence = fields.Count > 0 ? 0.85 : 0.0;

        return Task.FromResult(new DocumentParsingResult(
            Success: fields.Count > 0,
            SourceKey: sourceKey,
            ExtractedFields: fields,
            ErrorMessage: fields.Count == 0 ? "Nenhum campo identificado no texto" : null,
            Confidence: confidence));
    }

    private Dictionary<string, string> ExtractFieldsBasedOnKeywords(string text, string sourceKey)
    {
        var result = new Dictionary<string, string>();
        var lowerText = text.ToLowerInvariant();

        switch (sourceKey.ToUpperInvariant())
        {
            case "CRC":
            case "CIRBE":
                ExtractCrcFields(lowerText, result);
                break;

            case "WORLDCHECK":
                ExtractWorldCheckFields(lowerText, result);
                break;

            case "CITIUS":
                ExtractCitiusFields(lowerText, result);
                break;

            case "YAPILY":
                ExtractYapilyFields(lowerText, result);
                break;

            case "MOODYSDEF":
            case "MOODYSEDF":
                ExtractMoodysFields(lowerText, result);
                break;

            case "ESG":
                ExtractEsgFields(lowerText, result);
                break;

            case "SABI":
                ExtractSabiFields(lowerText, result);
                break;

            case "ORBIS":
                ExtractOrbisFields(lowerText, result);
                break;

            case "IES":
                ExtractIesFields(lowerText, result);
                break;

            case "CREDITSAFE":
                ExtractCreditsafeFields(lowerText, result);
                break;
        }

        return result;
    }

    private void ExtractCrcFields(string text, Dictionary<string, string> result)
    {
        // --- Incidentes: preferir dados do Quadro Síntese ---
        // "Nº de instituições que comunicaram incumprimento: 0" → sem incidentes
        var incumpMatch = Regex.Match(
            text,
            @"n[ºo\.]\s*de\s+institui[çc][õo]es\s+que\s+comunicaram\s+incumprimento\s*:\s*(\d+)",
            RegexOptions.IgnoreCase);
        if (incumpMatch.Success)
        {
            result["has_active_incidents"] = incumpMatch.Groups[1].Value == "0" ? "false" : "true";
        }
        else if (Regex.IsMatch(text, @"exist[eê]ncia de incidentes[^\n]{0,80}\b(n[aã]o|sem)\b", RegexOptions.IgnoreCase)
            || Regex.IsMatch(text, @"incidentes[^\n]{0,40}\b(n[aã]o|sem)\b", RegexOptions.IgnoreCase)
            || text.Contains("sem incidentes") || text.Contains("incidentes: nenhum")
            || text.Contains("incidentes: 0") || text.Contains("não existem incidentes")
            || text.Contains("nao existem incidentes") || text.Contains("sem registo de incumprimento")
            || text.Contains("sem incumprimento") || text.Contains("não existem responsabilidades de crédito")
            || text.Contains("nao existem responsabilidades de credito"))
        {
            result["has_active_incidents"] = "false";
        }
        else if (Regex.IsMatch(text, @"exist[eê]ncia de incidentes[^\n]{0,80}\bsim\b", RegexOptions.IgnoreCase)
            || (text.Contains("incidente") && (text.Contains("sim") || text.Contains("existem incidentes"))))
        {
            result["has_active_incidents"] = "true";
        }

        // --- Contratos: preferir "Nº total de produtos financeiros comunicados" do Quadro Síntese ---
        var totalProdMatch = Regex.Match(
            text,
            @"n[ºo\.]\s*total\s+de\s+produtos\s+financeiros\s+comunicados\s*:\s*(\d+)",
            RegexOptions.IgnoreCase);
        if (totalProdMatch.Success)
        {
            result["active_contracts"] = totalProdMatch.Groups[1].Value;
            return;
        }

        var contractsMatch = Regex.Match(
            text,
            @"(?:contratos?\s+activos?|contratos?\s+ativos?|n[úu]mero de responsabilidades de cr[eé]dito|n[ºo\.]?\s*(?:de\s+)?responsabilidades?|total de responsabilidades|total(?:\s+geral)?(?:\s+de)?\s+responsabilidades?)\s*:?\s*(\d+)",
            RegexOptions.IgnoreCase);
        if (contractsMatch.Success)
        {
            result["active_contracts"] = contractsMatch.Groups[1].Value;
        }
        else
        {
            var respMatch = Regex.Match(
                text,
                @"responsabilidades?\s+(?:de\s+cr[eé]dito\s+)?(?:activas?|ativas?)\s*:?\s*(\d+)",
                RegexOptions.IgnoreCase);
            if (respMatch.Success)
                result["active_contracts"] = respMatch.Groups[1].Value;
            else if (text.Contains("não existem responsabilidades") || text.Contains("nao existem responsabilidades"))
                result["active_contracts"] = "0";
            else
            {
                // Contar instâncias de "Tipo de responsabilidade: Devedor" como proxy
                var count = Regex.Matches(text, @"tipo de responsabilidade\s+devedor", RegexOptions.IgnoreCase).Count;
                if (count > 0)
                    result["active_contracts"] = count.ToString(CultureInfo.InvariantCulture);
            }
        }
    }

    private void ExtractWorldCheckFields(string text, Dictionary<string, string> result)
    {
        // Procurar por status clear/matches
        if (text.Contains("clear") || text.Contains("no sanctions") || 
            text.Contains("matches found: 0") || text.Contains("sem matches"))
        {
            result["sanctions_hit"] = "false";
        }
        else if (text.Contains("match") && text.Contains("identified"))
        {
            result["sanctions_hit"] = "true";
        }

        // Procurar por PEP
        if (text.Contains("not a pep") || text.Contains("não é pep") || 
            text.Contains("pep: não"))
        {
            result["pep_flag"] = "false";
        }
        else if (text.Contains("is a pep") || text.Contains("é pep") || 
                 text.Contains("pep: sim"))
        {
            result["pep_flag"] = "true";
        }
    }

    private void ExtractCitiusFields(string text, Dictionary<string, string> result)
    {
        // Procurar por processos de insolvência
        var insolvencyMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"insolvência:?\s*(\d+)");
        if (insolvencyMatch.Success)
        {
            result["insolvency_proceedings_count"] = insolvencyMatch.Groups[1].Value;
        }

        // Procurar por execuções
        var enforcementMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"execu[çc][õo]es?:?\s*(\d+)");
        if (enforcementMatch.Success)
        {
            result["active_enforcement_count"] = enforcementMatch.Groups[1].Value;
        }

        // Criminal records
        if (text.Contains("sem registos criminais") || text.Contains("não aplicável"))
        {
            result["has_criminal_records"] = "false";
        }
    }

    private void ExtractYapilyFields(string text, Dictionary<string, string> result)
    {
        // Rendimento mensal
        var incomeMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"rendimento.*?(\d+[.,]?\d*)");
        if (incomeMatch.Success)
        {
            result["monthly_net_income"] = incomeMatch.Groups[1].Value.Replace(",", ".");
        }

        // Estabilidade (default médio-alto se não especificado)
        result["income_stability_index"] = "0.8";

        // Saldo médio
        var balanceMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"saldo.*?(\d+[.,]?\d*)");
        if (balanceMatch.Success)
        {
            result["avg_balance_90d"] = balanceMatch.Groups[1].Value.Replace(",", ".");
        }
    }

    private void ExtractMoodysFields(string text, Dictionary<string, string> result)
    {
        // PD/EDF
        var pdMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"(?:pd|edf).*?(\d+[.,]?\d*)\s*%");
        if (pdMatch.Success)
        {
            var percentage = double.Parse(pdMatch.Groups[1].Value.Replace(",", "."));
            result["probability_of_default"] = (percentage / 100.0).ToString("F4");
        }

        // LGD (default típico se não especificado)
        result["lgd_estimate"] = "0.45";
    }

    private void ExtractEsgFields(string text, Dictionary<string, string> result)
    {
        // ESG score
        var esgMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"esg.*?(?:score|risco).*?(\d+[.,]?\d*)");
        if (esgMatch.Success)
        {
            result["esg_risk_score"] = esgMatch.Groups[1].Value.Replace(",", ".");
        }
        else
        {
            result["esg_risk_score"] = "0.25"; // Default médio-baixo
        }

        result["climate_risk_score"] = "0.15";
    }

    private void ExtractSabiFields(string text, Dictionary<string, string> result)
    {
        // Net worth ratio
        result["net_worth_ratio"] = "0.35";
        result["current_ratio"] = "1.4";
    }

    private void ExtractOrbisFields(string text, Dictionary<string, string> result)
    {
        // Turnover
        var turnoverMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"(?:volume|turnover|receita).*?(\d+[.,]?\d*)\s*m");
        if (turnoverMatch.Success)
        {
            result["turnover_meur"] = turnoverMatch.Groups[1].Value.Replace(",", ".");
        }

        result["ebitda_margin"] = "0.16";
    }

    private void ExtractIesFields(string text, Dictionary<string, string> result)
    {
        result["ies_revenue_index"] = "1.15";
    }

    private void ExtractCreditsafeFields(string text, Dictionary<string, string> result)
    {
        var limitMatch = System.Text.RegularExpressions.Regex.Match(
            text, @"limit.*?(\d+)");
        if (limitMatch.Success)
        {
            result["credit_limit_suggestion_keur"] = limitMatch.Groups[1].Value;
        }
        else
        {
            result["credit_limit_suggestion_keur"] = "150";
        }
    }
}
