using CreditAI.Infrastructure.Integrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Secrets;

public sealed class ConfigurationSecretResolver : ISecretResolver
{
    private readonly IConfiguration _configuration;
    private readonly KeyVaultSecretClient? _keyVault;
    private readonly IntegrationsOptions _integrations;

    public ConfigurationSecretResolver(
        IConfiguration configuration,
        IOptions<IntegrationsOptions> integrations,
        KeyVaultSecretClient? keyVault = null)
    {
        _configuration = configuration;
        _integrations = integrations.Value;
        _keyVault = keyVault;
    }

    public async Task<string?> GetSecretAsync(string secretName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(secretName))
            return null;

        if (_configuration[secretName] is { Length: > 0 } direct)
            return direct;

        var nested = _configuration[$"Secrets:{secretName}"];
        if (!string.IsNullOrWhiteSpace(nested))
            return nested;

        if (_keyVault is not null && _integrations.KeyVault.Enabled)
            return await _keyVault.GetSecretAsync(secretName, ct);

        return null;
    }
}
