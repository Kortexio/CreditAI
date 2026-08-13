namespace CreditAI.Infrastructure.Narrative;

/// <summary>
/// OpenAI-compatible LLM settings (<c>POST /v1/chat/completions</c>).
/// Works with any OpenAI-compatible host (vLLM, llama.cpp server, etc.) and optional ContextMemory.
/// Config section: <c>Llm</c> / env <c>LLM_*</c>.
/// </summary>
public sealed class LlmOptions
{
    public const string SectionName = "Llm";

    public bool Enabled { get; set; }

    /// <summary>Base URL without <c>/v1</c> (e.g. <c>http://localhost:8000</c>).</summary>
    public string BaseUrl { get; set; } = "http://localhost:8000";

    public string Model { get; set; } = "qwen3.5:9b";

    public double Temperature { get; set; } = 0.1;

    /// <summary>
    /// When false, the client asks the model not to emit chain-of-thought
    /// (prompt hint — no vendor-specific fields).
    /// </summary>
    public bool ThinkEnabled { get; set; }

    public int MaxGroundingRetries { get; set; } = 1;
}
