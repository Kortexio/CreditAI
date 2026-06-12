using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Integrations;

public sealed class IntegrationsStartupValidator : IHostedService
{
    private readonly IntegrationsOptions _options;
    private readonly ILogger<IntegrationsStartupValidator> _logger;

    public IntegrationsStartupValidator(
        IOptions<IntegrationsOptions> options,
        ILogger<IntegrationsStartupValidator> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        LogMode("CRC", _options.Crc);
        LogMode("CIRBE", _options.Cirbe);
        LogMode("Moody's EDF", _options.MoodysEdf);
        LogMode("ESG", _options.Esg);
        LogMode("Yapily", _options.Yapily);
        LogMode("Orbis", _options.Orbis);
        LogMode("SABI", _options.Sabi);
        LogMode("IES", _options.Ies);
        LogMode("Creditsafe", _options.Creditsafe);
        LogMode("World-Check", _options.WorldCheck);

        if (_options.KeyVault.Enabled)
            _logger.LogInformation("Key Vault ativo: {VaultUri}", _options.KeyVault.VaultUri);

        if (_options.Tenant.EnablePostgreSqlRls)
            _logger.LogInformation("PostgreSQL RLS ativo (app.tenant_id por sessao).");

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void LogMode(string name, IntegrationEndpointOptions endpoint)
    {
        _logger.LogInformation(
            "Integracao {Name}: Mode={Mode} BaseUrl={BaseUrl}",
            name,
            endpoint.Mode,
            string.IsNullOrWhiteSpace(endpoint.BaseUrl) ? "(n/a)" : endpoint.BaseUrl);
    }
}
