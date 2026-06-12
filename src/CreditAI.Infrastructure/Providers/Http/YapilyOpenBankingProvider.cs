using System.Net.Http.Headers;
using System.Text;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Providers.Http;

public sealed class YapilyOpenBankingProvider : HttpDataProviderBase
{
    public YapilyOpenBankingProvider(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ISecretResolver secrets,
        ILogger<YapilyOpenBankingProvider> logger)
        : base(httpClient, integrations.Value.Yapily, secrets, logger)
    {
    }

    public override string ProviderName => "Yapily";

    public override IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Consumer), nameof(ApplicantSegment.Sme)];

    protected override async Task ApplyAuthenticationAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Endpoint.ApplicationId)
            || string.IsNullOrWhiteSpace(Endpoint.ApiKeySecretName))
        {
            return;
        }

        var secret = await Secrets.GetSecretAsync(Endpoint.ApiKeySecretName, ct);
        if (string.IsNullOrWhiteSpace(secret))
            return;

        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{Endpoint.ApplicationId}:{secret}"));
        HttpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Basic", credentials);
    }
}
