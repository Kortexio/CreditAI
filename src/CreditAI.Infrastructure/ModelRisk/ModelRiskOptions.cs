namespace CreditAI.Infrastructure.ModelRisk;

public sealed class ModelRiskOptions
{
    public const string SectionName = "ModelRisk";

    public double PsiAlertThreshold { get; set; } = 0.25;

    public double PdDivergenceThreshold { get; set; } = 0.05;

    public int RollingWindowSize { get; set; } = 20;

    public int MinObservationsForPsi { get; set; } = 5;
}
