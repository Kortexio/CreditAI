namespace CreditAI.Application.Compliance;

/// <summary>
/// Parâmetros do núcleo F1 (Art. 22, apetite de risco consumo).
/// </summary>
public sealed class F1ComplianceOptions
{
    public const string SectionName = "F1Compliance";

    /// <summary>PD 12m máxima (apetite) para pessoa singular consumo antes de revisão humana obrigatória.</summary>
    public double MaxPd12mConsumer { get; set; } = 0.12;

    /// <summary>Duração mínima de revisão (ms) quando a revisão humana é obrigatória.</summary>
    public int MinReviewDurationMs { get; set; } = 5000;
}
