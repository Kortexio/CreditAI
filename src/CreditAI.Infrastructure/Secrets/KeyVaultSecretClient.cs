using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using CreditAI.Infrastructure.Integrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Secrets;

public sealed class KeyVaultSecretClient
{
    private readonly SecretClient? _client;
    private readonly ILogger<KeyVaultSecretClient> _logger;

    public KeyVaultSecretClient(IOptions<IntegrationsOptions> options, ILogger<KeyVaultSecretClient> logger)
    {
        _logger = logger;
        var vaultUri = options.Value.KeyVault.VaultUri;
        if (!string.IsNullOrWhiteSpace(vaultUri))
            _client = new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());
    }

    public async Task<string?> GetSecretAsync(string secretName, CancellationToken ct)
    {
        if (_client is null)
            return null;

        try
        {
            var response = await _client.GetSecretAsync(secretName, cancellationToken: ct);
            return response.Value.Value;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Key Vault: falha ao ler segredo {SecretName}", secretName);
            return null;
        }
    }
}
