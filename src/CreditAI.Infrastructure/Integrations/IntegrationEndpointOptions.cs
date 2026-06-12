namespace CreditAI.Infrastructure.Integrations;

public sealed class IntegrationEndpointOptions
{
    /// <summary>Stub (dev) ou Production (HTTP real).</summary>
    public string Mode { get; set; } = "Stub";

    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Nome do segredo no Key Vault ou chave em Configuration (ex. Integrations:Yapily:ApiKey).</summary>
    public string? ApiKeySecretName { get; set; }

    /// <summary>ID da aplicação para Basic auth (ex. Yapily applicationUuid).</summary>
    public string? ApplicationId { get; set; }

    public string HealthPath { get; set; } = "/health";

    public string FetchPathTemplate { get; set; } = "/subjects/{subjectRef}";

    public int TimeoutSeconds { get; set; } = 30;

    public bool IsProduction =>
        string.Equals(Mode, "Production", StringComparison.OrdinalIgnoreCase);
}
