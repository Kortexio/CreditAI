using System.Net.Http.Json;
using System.Text.Json;
using CreditAI.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Narrative;

public sealed class OllamaNarrativeLlmClient : INarrativeLlmClient
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaNarrativeLlmClient> _logger;

    public OllamaNarrativeLlmClient(
        HttpClient httpClient,
        IOptions<OllamaOptions> options,
        ILogger<OllamaNarrativeLlmClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<NarrativeLlmResponse?> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct,
        LlmRequestOptions? options = null)
    {
        if (!_options.Enabled)
        {
            _logger.LogWarning("Ollama desabilitado na configuração (Ollama:Enabled=false).");
            return null;
        }

        var thinkEnabled = options?.ThinkEnabled ?? _options.ThinkEnabled;
        var jsonFormat = options?.JsonFormat ?? false;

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

        if (!thinkEnabled)
            payload["think"] = false;
        if (jsonFormat)
            payload["format"] = "json";

        try
        {
            using var response = await _httpClient.PostAsJsonAsync("/v1/chat/completions", payload, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning(
                    "Ollama respondeu {StatusCode} em {BaseUrl}. Modelo={Model}. Resposta={Body}",
                    (int)response.StatusCode, _options.BaseUrl, _options.Model, body);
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
                        "Ollama devolveu content vazio; a usar reasoning ({Length} chars). Considere ThinkEnabled=false.",
                        content.Length);
                }
            }

            if (string.IsNullOrWhiteSpace(content))
            {
                _logger.LogWarning(
                    "Ollama respondeu 200 mas sem content/reasoning útil em {BaseUrl} (modelo {Model}).",
                    _options.BaseUrl, _options.Model);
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
                "Falha ao contactar Ollama em {BaseUrl} (modelo {Model}). Verifique rede/firewall e OLLAMA_HOST=0.0.0.0 no servidor.",
                _options.BaseUrl, _options.Model);
            return null;
        }
    }
}
