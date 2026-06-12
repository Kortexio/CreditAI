namespace CreditAI.Infrastructure.Integrations;

public sealed class IntegrationsOptions
{
    public const string SectionName = "Integrations";

    public IntegrationEndpointOptions Crc { get; set; } = new();

    public IntegrationEndpointOptions Cirbe { get; set; } = new();

    public BpnetCrcOptions Bpnet { get; set; } = new();

    public BdeCirbeOptions BdeCirbe { get; set; } = new();

    public IntegrationEndpointOptions Yapily { get; set; } = new();

    public IntegrationEndpointOptions Orbis { get; set; } = new();

    public IntegrationEndpointOptions Sabi { get; set; } = new();

    public IntegrationEndpointOptions Ies { get; set; } = new();

    public IntegrationEndpointOptions Creditsafe { get; set; } = new();

    public IntegrationEndpointOptions MoodysEdf { get; set; } = new();

    public IntegrationEndpointOptions Esg { get; set; } = new();

    public IntegrationEndpointOptions Citius { get; set; } = new();

    public IntegrationEndpointOptions WorldCheck { get; set; } = new();

    public KeyVaultIntegrationOptions KeyVault { get; set; } = new();

    public TenantIntegrationOptions Tenant { get; set; } = new();
}

public sealed class BpnetCrcOptions
{
    public string ConsultPathTemplate { get; set; } = "/api/v1/crc/consult/{requestId}";

    public string MonthlyReportPath { get; set; } = "/api/v1/crc/monthly-report";

    /// <summary>Segredo Key Vault (PFX base64) ou caminho local em dev.</summary>
    public string? ClientCertificateSecretName { get; set; }

    public string? ClientCertificatePath { get; set; }

    public string? ClientCertificatePasswordSecretName { get; set; }

    public string? ClientCertificatePassword { get; set; }
}

public sealed class KeyVaultIntegrationOptions
{
    public string? VaultUri { get; set; }

    public bool Enabled => !string.IsNullOrWhiteSpace(VaultUri);
}

public sealed class TenantIntegrationOptions
{
    public bool EnablePostgreSqlRls { get; set; }

    public bool EnableEfTenantFilter { get; set; } = true;
}
