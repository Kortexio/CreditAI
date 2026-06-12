using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Secrets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Providers.Http;

public sealed class MoodysEdfDataProvider : HttpDataProviderBase
{
    public MoodysEdfDataProvider(
        HttpClient httpClient,
        IOptions<IntegrationsOptions> integrations,
        ISecretResolver secrets,
        ILogger<MoodysEdfDataProvider> logger)
        : base(httpClient, integrations.Value.MoodysEdf, secrets, logger)
    {
    }

    public override string ProviderName => "Moodys-EDF";
    public override IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Sme), nameof(ApplicantSegment.Corporate)];
}
