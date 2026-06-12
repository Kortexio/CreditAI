using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Providers;

public sealed class StubEsgRatingsProvider : IDataProvider
{
    public string ProviderName => "ESG-STUB";
    public bool IsRegulatorySource => false;
    public IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Sme), nameof(ApplicantSegment.Corporate)];

    public Task<ProviderFetchResult> FetchAsync(DataProviderFetchCommand command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!SupportedSegments.Contains(command.Segment, StringComparer.OrdinalIgnoreCase))
            return Task.FromResult(Failed(command, "Segmento nao suportado."));

        var seed = Math.Abs(command.RequestId.GetHashCode());
        var metrics = new Dictionary<string, double>
        {
            ["esg_risk_score"] = Math.Clamp(0.15 + (seed % 12) * 0.04, 0.05, 0.85),
            ["esg_controversy_index"] = Math.Clamp((seed % 6) * 0.08, 0, 0.6),
            ["climate_risk_score"] = Math.Clamp(0.1 + (seed % 8) * 0.05, 0.05, 0.75)
        };

        return Task.FromResult(new ProviderFetchResult(
            command.RequestId,
            ProviderName,
            true,
            metrics,
            null,
            DateTimeOffset.UtcNow));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new ProviderHealthDto(ProviderName, false, true, 16, "Sustainalytics / MSCI ESG stub"));
    }

    private static ProviderFetchResult Failed(DataProviderFetchCommand command, string reason) =>
        new(command.RequestId, "ESG-STUB", false, new Dictionary<string, double>(), reason, DateTimeOffset.UtcNow);
}
