using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Providers;

public sealed class StubSabiProvider : IDataProvider
{
    public string ProviderName => "SABI-STUB";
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
            ["net_worth_ratio"] = 0.35 + (Math.Abs(command.RequestId.GetHashCode()) % 8) * 0.03,
            ["current_ratio"] = 1.1 + (Math.Abs(command.RequestId.GetHashCode()) % 6) * 0.05
        };
        return Task.FromResult(new ProviderFetchResult(command.RequestId, ProviderName, true, metrics, null, DateTimeOffset.UtcNow));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct) =>
        Task.FromResult(new ProviderHealthDto(ProviderName, false, true, 18, "SABI / Informa stub"));
}
