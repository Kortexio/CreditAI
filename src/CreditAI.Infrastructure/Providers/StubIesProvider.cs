using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Providers;

public sealed class StubIesProvider : IDataProvider
{
    public string ProviderName => "IES-STUB";
    public bool IsRegulatorySource => false;
    public IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Sme), nameof(ApplicantSegment.Corporate)];

    public Task<ProviderFetchResult> FetchAsync(DataProviderFetchCommand command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!SupportedSegments.Any(s => string.Equals(s, command.Segment, StringComparison.OrdinalIgnoreCase)))
            return Task.FromResult(new ProviderFetchResult(command.RequestId, ProviderName, false, new Dictionary<string, double>(), "Segmento nao suportado.", DateTimeOffset.UtcNow));

        var metrics = new Dictionary<string, double>
        {
            ["ies_revenue_index"] = 0.6 + (Math.Abs(command.RequestId.GetHashCode()) % 10) * 0.03
        };
        return Task.FromResult(new ProviderFetchResult(command.RequestId, ProviderName, true, metrics, null, DateTimeOffset.UtcNow));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct) =>
        Task.FromResult(new ProviderHealthDto(ProviderName, false, true, 22, "IES AT stub"));
}
