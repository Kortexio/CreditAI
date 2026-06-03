using System.Security.Cryptography.X509Certificates;
using CreditAI.Infrastructure.Integrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Secrets;

public sealed class ClientCertificateLoader
{
    private readonly ISecretResolver _secrets;
    private readonly BpnetCrcOptions _bpnet;
    private readonly ILogger<ClientCertificateLoader> _logger;

    public ClientCertificateLoader(
        ISecretResolver secrets,
        IOptions<IntegrationsOptions> integrations,
        ILogger<ClientCertificateLoader> logger)
    {
        _secrets = secrets;
        _bpnet = integrations.Value.Bpnet;
        _logger = logger;
    }

    public async Task<X509Certificate2?> LoadBpnetClientCertificateAsync(CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_bpnet.ClientCertificatePath)
            && File.Exists(_bpnet.ClientCertificatePath))
        {
            var password = _bpnet.ClientCertificatePassword
                ?? await _secrets.GetSecretAsync(_bpnet.ClientCertificatePasswordSecretName ?? "", ct);
            return new X509Certificate2(
                _bpnet.ClientCertificatePath,
                password ?? string.Empty,
                X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet);
        }

        if (string.IsNullOrWhiteSpace(_bpnet.ClientCertificateSecretName))
            return null;

        var pfxBase64 = await _secrets.GetSecretAsync(_bpnet.ClientCertificateSecretName, ct);
        if (string.IsNullOrWhiteSpace(pfxBase64))
        {
            _logger.LogWarning("Certificado BPnet nao encontrado (secret {Secret})", _bpnet.ClientCertificateSecretName);
            return null;
        }

        var pfxPassword = _bpnet.ClientCertificatePassword
            ?? await _secrets.GetSecretAsync(_bpnet.ClientCertificatePasswordSecretName ?? "", ct)
            ?? string.Empty;

        var bytes = Convert.FromBase64String(pfxBase64);
        return new X509Certificate2(
            bytes,
            pfxPassword,
            X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet);
    }
}
