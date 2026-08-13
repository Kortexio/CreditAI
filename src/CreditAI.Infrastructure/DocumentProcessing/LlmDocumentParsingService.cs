using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.Narrative;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.DocumentProcessing;

/// <summary>
/// ServiÃ§o de parsing de documentos via OpenAI-compatible LLM.
/// Extrai dados estruturados de texto nÃ£o estruturado.
/// </summary>
public sealed class LlmDocumentParsingService : IDocumentParsingService
{
    private readonly INarrativeLlmClient _llmClient;
    private readonly ILogger<LlmDocumentParsingService> _logger;

    public LlmDocumentParsingService(
        INarrativeLlmClient llmClient,
        IOptions<LlmOptions> llmOptions,
        ILogger<LlmDocumentParsingService> logger)
    {
        _llmClient = llmClient;
        _logger = logger;
    }

    public async Task<DocumentParsingResult> ParseAsync(
        string extractedText,
        string sourceKey,
        string segment,
        CancellationToken ct)
    {
        sourceKey = ManualDataEntryPolicy.NormalizeSourceKey(sourceKey);

        if (string.IsNullOrWhiteSpace(extractedText))
        {
            return new DocumentParsingResult(false, sourceKey, 
                new Dictionary<string, string>(), 
                "Texto vazio para parsing");
        }

        var fieldDefinitions = ManualDataEntryPolicy.FieldDefinitions(sourceKey);
        if (fieldDefinitions.Count == 0)
        {
            return new DocumentParsingResult(false, sourceKey, 
                new Dictionary<string, string>(), 
                $"Fonte desconhecida: {sourceKey}");
        }

        var systemPrompt = BuildSystemPrompt(sourceKey, fieldDefinitions);
        var userPrompt = BuildUserPrompt(extractedText, fieldDefinitions);

        var llmResponse = await _llmClient.GenerateAsync(
            systemPrompt,
            userPrompt,
            ct,
            new LlmRequestOptions(ThinkEnabled: false, JsonFormat: true));

        if (llmResponse == null || string.IsNullOrWhiteSpace(llmResponse.Content))
        {
            return await FallbackOrFailureAsync(extractedText, sourceKey, segment, ct,
                llmResponded: false,
                "IA sem resposta Ãºtil (timeout ou modelo inacessÃ­vel).");
        }

        var normalizedContent = NormalizeLlmContent(llmResponse.Content);
        var parsedFields = ExtractFieldsFromLlmResponse(normalizedContent, fieldDefinitions);

        if (parsedFields.Count == 0)
        {
            _logger.LogWarning(
                "IA respondeu mas nÃ£o extraiu campos para {SourceKey}. ConteÃºdo ({Len} chars): {Preview}",
                sourceKey,
                llmResponse.Content.Length,
                llmResponse.Content.Length > 300 ? llmResponse.Content[..300] + "â€¦" : llmResponse.Content);

            return await FallbackOrFailureAsync(extractedText, sourceKey, segment, ct,
                llmResponded: true,
                "IA respondeu mas nÃ£o extraiu campos vÃ¡lidos â€” use o texto OCR para preencher manualmente.");
        }

        var confidence = CalculateConfidence(parsedFields, fieldDefinitions);
        return new DocumentParsingResult(true, sourceKey, parsedFields, null, confidence);
    }

    private async Task<DocumentParsingResult> FallbackOrFailureAsync(
        string extractedText,
        string sourceKey,
        string segment,
        CancellationToken ct,
        bool llmResponded,
        string primaryError)
    {
        var fallback = await new StubDocumentParsingService().ParseAsync(extractedText, sourceKey, segment, ct);
        if (fallback.Success && fallback.ExtractedFields.Count > 0)
        {
            var infoMessage = llmResponded
                ? "Campos sugeridos por anÃ¡lise local do OCR. A IA respondeu mas nÃ£o devolveu JSON vÃ¡lido â€” reviste os valores."
                : "Campos sugeridos por anÃ¡lise local do OCR (IA sem resposta).";

            return new DocumentParsingResult(
                true,
                sourceKey,
                fallback.ExtractedFields,
                ErrorMessage: infoMessage,
                fallback.Confidence * 0.85);
        }

        return new DocumentParsingResult(false, sourceKey, new Dictionary<string, string>(), primaryError);
    }

    private static string NormalizeLlmContent(string content)
    {
        var cleaned = content;
        var thinkOpen = "<" + "think" + ">";
        var thinkClose = "</" + "think" + ">";
        cleaned = Regex.Replace(
            cleaned,
            Regex.Escape(thinkOpen) + @"[\s\S]*?" + Regex.Escape(thinkClose),
            string.Empty,
            RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"<\|think\|>[\s\S]*?<\|/think\|>", string.Empty, RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"<think>[\s\S]*?</think>", string.Empty, RegexOptions.IgnoreCase);

        var codeBlock = Regex.Match(cleaned, @"```(?:json)?\s*([\s\S]*?)```", RegexOptions.IgnoreCase);
        if (codeBlock.Success)
            return codeBlock.Groups[1].Value.Trim();

        var embeddedJson = TryExtractLastValidJsonObject(cleaned);
        if (embeddedJson is not null)
            return embeddedJson;

        return cleaned.Trim();
    }

    private static string? TryExtractLastValidJsonObject(string text)
    {
        string? lastValid = null;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '{')
                continue;

            var candidate = ReadBalancedJsonObject(text, i);
            if (candidate is null)
                continue;

            try
            {
                using var doc = JsonDocument.Parse(candidate);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                    lastValid = candidate;
            }
            catch (JsonException)
            {
                // ignorar fragmentos invÃ¡lidos no raciocÃ­nio do modelo
            }
        }

        return lastValid;
    }

    private static string? ReadBalancedJsonObject(string text, int start)
    {
        if (start >= text.Length || text[start] != '{')
            return null;

        var depth = 0;
        for (var i = start; i < text.Length; i++)
        {
            if (text[i] == '{')
                depth++;
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                    return text[start..(i + 1)];
            }
        }

        return null;
    }

    private string BuildSystemPrompt(string sourceKey, IReadOnlyList<ManualDataFieldDefinition> fields)
    {
        var schema = BuildJsonSchema(fields);

        return
            $"You are a data extraction assistant for Portuguese and Spanish financial/regulatory documents (source: {sourceKey}).\n\n" +
            "TASK: Extract the specified fields from the document text provided by the user.\n\n" +
            $"OUTPUT: Return ONLY a valid JSON object with this exact schema:\n{schema}\n\n" +
            "RULES:\n" +
            "- Return ONLY the JSON object. No explanation, no markdown, no code blocks.\n" +
            "- For boolean fields: use true or false (no quotes).\n" +
            "- For number fields: use a bare number (e.g. 3 or 0.45). No currency symbols or % signs.\n" +
            "- If a field is not found in the document, use null.\n" +
            "- Be conservative: if unsure, use null.\n" +
            "- Do NOT include any extra keys beyond those specified.";
    }

    private static string BuildJsonSchema(IReadOnlyList<ManualDataFieldDefinition> fields)
    {
        var lines = fields.Select(f =>
        {
            var example = f.DataType switch
            {
                "boolean" => "true",
                "number" => "0",
                _ => "\"value\""
            };
            var note = f.Required ? "required" : "optional, null if missing";
            return $"  \"{f.Key}\": {example}  // {f.Label} ({note})";
        });
        return "{\n" + string.Join(",\n", lines) + "\n}";
    }

    private string BuildUserPrompt(string extractedText, IReadOnlyList<ManualDataFieldDefinition> fields)
    {
        var fieldsList = string.Join(", ", fields.Select(f => $"{f.Key} ({f.DataType})"));

        // Para documentos longos: incluir inÃ­cio + fim (onde estÃ£o resumos e totais do CRC)
        const int windowChars = 7000;
        const int tailChars = 2000;

        string textForLlm;
        if (extractedText.Length <= windowChars + tailChars)
        {
            textForLlm = extractedText;
        }
        else
        {
            var head = extractedText[..windowChars];
            var tail = extractedText[^tailChars..];
            textForLlm = head + "\n\n[... middle section omitted ...]\n\n" + tail;
        }

        return $"Document text:\n\n{textForLlm}\n\n---\n\nExtract these fields: {fieldsList}.\n" +
               "IMPORTANT: Use the summary/totals section at the end of the document when available.\n" +
               "Return ONLY the JSON object.";
    }

    private Dictionary<string, string> ExtractFieldsFromLlmResponse(
        string llmContent, 
        IReadOnlyList<ManualDataFieldDefinition> expectedFields)
    {
        var result = new Dictionary<string, string>();
        var jsonPayload = TryExtractLastValidJsonObject(llmContent) ?? llmContent;

        try
        {
            using var doc = JsonDocument.Parse(jsonPayload);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return TryRegexFieldExtraction(llmContent, expectedFields, result);

            foreach (var field in expectedFields)
            {
                if (!TryGetPropertyIgnoreCase(root, field.Key, out var value))
                    continue;

                var stringValue = CoerceToFieldString(value, field);
                if (stringValue is not null)
                    result[field.Key] = stringValue;
            }

            if (result.Count > 0)
                return result;
        }
        catch (JsonException)
        {
            // continuar para regex
        }

        return TryRegexFieldExtraction(llmContent, expectedFields, result);
    }

    private static Dictionary<string, string> TryRegexFieldExtraction(
        string llmContent,
        IReadOnlyList<ManualDataFieldDefinition> expectedFields,
        Dictionary<string, string> result)
    {
        foreach (var field in expectedFields)
        {
            var pattern = $@"""{Regex.Escape(field.Key)}""?\s*:\s*(""([^""\\]|\\.)*""|true|false|null|-?\d+(?:\.\d+)?|\[[^\]]*\])";
            var match = Regex.Match(llmContent, pattern, RegexOptions.IgnoreCase);
            if (!match.Success)
                continue;

            var raw = match.Groups[1].Value.Trim().Trim('"');
            if (!string.IsNullOrWhiteSpace(raw) && !string.Equals(raw, "null", StringComparison.OrdinalIgnoreCase))
                result[field.Key] = raw;
        }

        return result;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement root, string key, out JsonElement value)
    {
        if (root.TryGetProperty(key, out value))
            return true;

        foreach (var property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, key, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? CoerceToFieldString(JsonElement value, ManualDataFieldDefinition field)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
            {
                var s = value.GetString();
                return string.IsNullOrWhiteSpace(s) || string.Equals(s, "null", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : s;
            }
            case JsonValueKind.Number:
                return value.TryGetInt64(out var integer)
                    ? integer.ToString(CultureInfo.InvariantCulture)
                    : value.GetDouble().ToString("F2", CultureInfo.InvariantCulture);
            case JsonValueKind.True:
                return "true";
            case JsonValueKind.False:
                return "false";
            case JsonValueKind.Null:
                return null;
            case JsonValueKind.Array:
                if (field.Key.Contains("contract", StringComparison.OrdinalIgnoreCase)
                    || field.Key.Contains("count", StringComparison.OrdinalIgnoreCase)
                    || field.Key.Contains("proceedings", StringComparison.OrdinalIgnoreCase))
                {
                    return value.GetArrayLength().ToString(CultureInfo.InvariantCulture);
                }

                return null;
            default:
                return null;
        }
    }

    private double CalculateConfidence(
        IReadOnlyDictionary<string, string> extractedFields, 
        IReadOnlyList<ManualDataFieldDefinition> expectedFields)
    {
        if (expectedFields.Count == 0)
            return 0.0;

        var requiredFields = expectedFields.Where(f => f.Required).ToList();
        if (requiredFields.Count == 0)
            return extractedFields.Count > 0 ? 0.8 : 0.0;

        var extractedRequiredCount = requiredFields.Count(f => extractedFields.ContainsKey(f.Key));
        return (double)extractedRequiredCount / requiredFields.Count;
    }
}
