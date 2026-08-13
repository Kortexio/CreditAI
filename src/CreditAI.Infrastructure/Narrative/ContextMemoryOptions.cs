namespace CreditAI.Infrastructure.Narrative;

/// <summary>
/// Optional [ContextMemory](https://github.com/Kortexio/ContextMemory) gateway.
/// When <see cref="IsConfigured"/>, narrative/LLM HTTP goes to CM (<c>/v1/chat/completions</c>);
/// otherwise CreditAI calls any OpenAI-compatible endpoint via <see cref="LlmOptions"/>.
/// </summary>
public sealed class ContextMemoryOptions
{
    public const string SectionName = "ContextMemory";

    /// <summary>Gateway base URL, e.g. <c>http://localhost:5100</c>.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public string AppId { get; set; } = "creditai";

    public string ApiKey { get; set; } = string.Empty;

    public string UserId { get; set; } = "creditai-jobs";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl) && !string.IsNullOrWhiteSpace(ApiKey);
}
