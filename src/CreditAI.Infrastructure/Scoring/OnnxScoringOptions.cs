namespace CreditAI.Infrastructure.Scoring;

public sealed class OnnxScoringOptions
{
    public const string SectionName = "Scoring:Onnx";

    public bool Enabled { get; set; }

    public string ArtifactsDirectory { get; set; } = "artifacts/onnx";

    /// <summary>
    /// Em dev/teste: simula inferência ONNX quando o ficheiro .onnx não existe (blueprint §8.1 — caminho de integração).
    /// </summary>
    public bool UseSimulatorWhenArtifactMissing { get; set; }

    public string[] FeatureOrder { get; set; } =
    [
        "debt_ratio",
        "income_stability",
        "external_incidents_12m",
        "leverage_ratio",
        "sector_risk"
    ];
}
