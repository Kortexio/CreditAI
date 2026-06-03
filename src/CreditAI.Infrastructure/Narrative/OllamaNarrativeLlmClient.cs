using System.Net.Http.Json;
using System.Text.Json;
using CreditAI.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Narrative;

public sealed class OllamaNarrativeLlmClient : INarrativeLlmClient
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;

    public OllamaNarrativeLlmClient(HttpClient httpClient, IOptions<OllamaOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<NarrativeLlmResponse?> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct)
    {
        if (!_options.Enabled)
            return null;

        var payload = new
        {
            model = _options.Model,
            temperature = _options.Temperature,
            stream = false,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        using var response = await _httpClient.PostAsJsonAsync("/v1/chat/completions", payload, ct);
        if (!response.IsSuccessStatusCode)
            return null;

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var root = document.RootElement;

        if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            return null;

        var content = choices[0].GetProperty("message").GetProperty("content").GetString();
        if (string.IsNullOrWhiteSpace(content))
            return null;

        var modelVersion = root.TryGetProperty("model", out var modelElement)
            ? modelElement.GetString() ?? _options.Model
            : _options.Model;

        return new NarrativeLlmResponse(content.Trim(), modelVersion);
    }
}
