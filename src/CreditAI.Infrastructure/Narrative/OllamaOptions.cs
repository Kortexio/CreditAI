namespace CreditAI.Infrastructure.Narrative;

public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    public bool Enabled { get; set; }

    public string BaseUrl { get; set; } = "http://localhost:11434";

    public string Model { get; set; } = "qwen3.5:9b";

    public double Temperature { get; set; } = 0.1;

    public int MaxGroundingRetries { get; set; } = 1;
}
