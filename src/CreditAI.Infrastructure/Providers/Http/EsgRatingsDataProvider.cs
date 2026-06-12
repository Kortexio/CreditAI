using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Providers.Http;

public sealed class EsgRatingsDataProvider : HttpDataProviderBase
{
    public EsgRatingsDataProvider(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ISecretResolver secrets,
        ILogger<EsgRatingsDataProvider> logger)
        : base(httpClient, integrations.Value.Esg, secrets, logger)
    {
    }

    public override string ProviderName => "ESG";
    public override IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Sme), nameof(ApplicantSegment.Corporate)];
}
