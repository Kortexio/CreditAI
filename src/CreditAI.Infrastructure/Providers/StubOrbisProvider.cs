using System.Diagnostics;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Providers;

public sealed class StubOrbisProvider : IDataProvider
{
    public string ProviderName => "Orbis-STUB";
    public bool IsRegulatorySource => false;
    public IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Sme), nameof(ApplicantSegment.Corporate)];

    public Task<ProviderFetchResult> FetchAsync(DataProviderFetchCommand command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!SupportedSegments.Contains(command.Segment, StringComparer.OrdinalIgnoreCase))
            return Task.FromResult(Failed(command, "Segmento nao suportado."));

        var metrics = new Dictionary<string, double>
        {
            ["turnover_meur"] = 2.5 + Math.Abs(command.RequestId.GetHashCode()) % 20,
            ["ebitda_margin"] = 0.08 + (Math.Abs(command.RequestId.GetHashCode()) % 5) * 0.01
        };
        return Task.FromResult(new ProviderFetchResult(command.RequestId, ProviderName, true, metrics, null, DateTimeOffset.UtcNow));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new ProviderHealthDto(ProviderName, false, true, 12, "Orbis BvD stub"));
    }

    private static ProviderFetchResult Failed(DataProviderFetchCommand command, string reason) =>
        new(command.RequestId, "Orbis-STUB", false, new Dictionary<string, double>(), reason, DateTimeOffset.UtcNow);
}
