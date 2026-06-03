namespace CreditAI.Application.Abstractions;

public interface INarrativeLlmClient
{
    Task<NarrativeLlmResponse?> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken ct);
}

public sealed record NarrativeLlmResponse(string Content, string ModelVersion);
