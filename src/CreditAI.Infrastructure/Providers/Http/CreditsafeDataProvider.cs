using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Providers.Http;

public sealed class CreditsafeDataProvider : HttpDataProviderBase
{
    public CreditsafeDataProvider(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ISecretResolver secrets,
        ILogger<CreditsafeDataProvider> logger)
        : base(httpClient, integrations.Value.Creditsafe, secrets, logger)
    {
    }

    public override string ProviderName => "Creditsafe";

    public override IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Consumer), nameof(ApplicantSegment.Sme), nameof(ApplicantSegment.Corporate)];
}
