using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Providers;

public sealed class StubCreditsafeProvider : IDataProvider
{
    public string ProviderName => "Creditsafe-STUB";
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
            ["credit_limit_suggestion_keur"] = 50 + Math.Abs(command.RequestId.GetHashCode()) % 200
        };
        return Task.FromResult(new ProviderFetchResult(command.RequestId, ProviderName, true, metrics, null, DateTimeOffset.UtcNow));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct) =>
        Task.FromResult(new ProviderHealthDto(ProviderName, false, true, 15, "Creditsafe stub"));
}
