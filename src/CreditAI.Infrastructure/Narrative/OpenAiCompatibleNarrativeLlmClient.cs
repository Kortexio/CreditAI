using System.Net.Http.Json;
using System.Text.Json;
using CreditAI.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Narrative;

/// <summary>
/// Narrative LLM over OpenAI-compatible <c>POST /v1/chat/completions</c>
/// (vLLM, llama.cpp, ContextMemory gateway, …).
/// </summary>
public sealed class OpenAiCompatibleNarrativeLlmClient : INarrativeLlmClient
{
    private readonly HttpClient _httpClient;
    private readonly LlmOptions _options;
    private readonly ContextMemoryOptions _cmOptions;
    private readonly ILogger<OpenAiCompatibleNarrativeLlmClient> _logger;
    private readonly bool _viaContextMemory;

    public OpenAiCompatibleNarrativeLlmClient(
        HttpClient httpClient,
        IOptions<LlmOptions> options,
        IOptions<ContextMemoryOptions> cmOptions,
        ILogger<OpenAiCompatibleNarrativeLlmClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _cmOptions = cmOptions.Value;
        _logger = logger;
        _viaContextMemory = _cmOptions.IsConfigured;
    }

    public async Task<NarrativeLlmResponse?> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct,
        LlmRequestOptions? options = null)
    {
        if (!_viaContextMemory && !_options.Enabled)
        {
            _logger.LogWarning("LLM desabilitado (Llm:Enabled=false e ContextMemory não configurado).");
            return null;
        }

        var thinkEnabled = options?.ThinkEnabled ?? _options.ThinkEnabled;
        var jsonFormat = options?.JsonFormat ?? false;
        var endpointLabel = _viaContextMemory ? _cmOptions.BaseUrl : _options.BaseUrl;

        if (!thinkEnabled)
        {
            systemPrompt += """

                Do not use chain-of-thought or hidden reasoning. Reply with the final answer only.
                """;
        }

        if (jsonFormat)
        {
            systemPrompt += """

                Reply with a single valid JSON object only. No markdown fences.
                """;
        }

        var payload = new Dictionary<string, object?>
        {
            ["model"] = _options.Model,
            ["temperature"] = _options.Temperature,
            ["stream"] = false,
            ["messages"] = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        // OpenAI-compatible only — no vendor-specific think/format fields.
        if (jsonFormat)
            payload["response_format"] = new { type = "json_object" };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("v1/chat/completions", payload, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning(
                    "LLM respondeu {StatusCode} em {BaseUrl} (viaCM={ViaCm}). Modelo={Model}. Resposta={Body}",
                    (int)response.StatusCode, endpointLabel, _viaContextMemory, _options.Model, body);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = document.RootElement;

            if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
                return null;

            var message = choices[0].GetProperty("message");
            var content = message.TryGetProperty("content", out var contentElement)
                ? contentElement.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(content)
                && message.TryGetProperty("reasoning", out var reasoningElement))
            {
                content = reasoningElement.GetString();
                if (!string.IsNullOrWhiteSpace(content))
                {
                    _logger.LogInformation(
                        "LLM devolveu content vazio; a usar reasoning ({Length} chars). Considere Llm:ThinkEnabled=false.",
                        content.Length);
                }
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                _logger.LogWarning(
                    "LLM respondeu 200 mas sem content/reasoning útil em {BaseUrl} (modelo {Model}).",
                    endpointLabel, _options.Model);
                return null;
            }

            var modelVersion = root.TryGetProperty("model", out var modelElement)
                ? modelElement.GetString() ?? _options.Model
                : _options.Model;

            return new NarrativeLlmResponse(content.Trim(), modelVersion);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Falha ao contactar LLM OpenAI-compatible em {BaseUrl} (viaCM={ViaCm}, modelo {Model}).",
                endpointLabel, _viaContextMemory, _options.Model);
            return null;
        }
    }
}
