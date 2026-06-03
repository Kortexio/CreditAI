namespace CreditAI.Infrastructure.ModelRisk;

public sealed class ModelPromotionThresholds
{
    public const string SectionName = "ModelPromotion";

    public double MinAuc { get; set; } = 0.65;

    public double MinGini { get; set; } = 0.35;

    public double MaxBrier { get; set; } = 0.25;

    public double MaxPsi { get; set; } = 0.25;

    public double MaxPdCalibrationGap { get; set; } = 0.05;
}
