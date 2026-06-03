namespace CreditAI.Infrastructure.Monitoring;

public sealed class EarlyWarningBatchOptions
{
    public const string SectionName = "EarlyWarning:Batch";

    public bool Enabled { get; set; } = true;

    public int IntervalMinutes { get; set; } = 60;

    public int BatchSize { get; set; } = 25;

    public int LookbackDays { get; set; } = 90;
}
