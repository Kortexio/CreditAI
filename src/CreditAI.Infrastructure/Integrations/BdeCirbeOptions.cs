namespace CreditAI.Infrastructure.Integrations;

public sealed class BdeCirbeOptions
{
    public string ConsultPathTemplate { get; set; } = "/api/v1/cirbe/consult/{requestId}";
}
