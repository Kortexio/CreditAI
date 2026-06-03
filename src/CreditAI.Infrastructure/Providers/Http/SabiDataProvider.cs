using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Providers.Http;

public sealed class SabiDataProvider : HttpDataProviderBase
{
    public SabiDataProvider(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ISecretResolver secrets,
        ILogger<SabiDataProvider> logger)
        : base(httpClient, integrations.Value.Sabi, secrets, logger)
    {
    }

    public override string ProviderName => "SABI";

    public override IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Sme), nameof(ApplicantSegment.Corporate)];
}
