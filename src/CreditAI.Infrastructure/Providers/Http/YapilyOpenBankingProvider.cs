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
}
