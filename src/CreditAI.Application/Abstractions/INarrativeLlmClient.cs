namespace CreditAI.Application.Abstractions;

public sealed record LlmRequestOptions(bool ThinkEnabled = true, bool JsonFormat = false);

public interface INarrativeLlmClient
{
    Task<NarrativeLlmResponse?> GenerateAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken ct,
        LlmRequestOptions? options = null);
}

public sealed record NarrativeLlmResponse(string Content, string ModelVersion);
