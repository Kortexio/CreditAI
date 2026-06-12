using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Providers;

public sealed class StubMoodysEdfProvider : IDataProvider
{
    public string ProviderName => "Moodys-EDF-STUB";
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
            ["probability_of_default"] = Math.Clamp(0.01 + (seed % 40) * 0.005, 0.01, 0.35),
            ["lgd_estimate"] = Math.Clamp(0.25 + (seed % 10) * 0.02, 0.2, 0.65),
            ["edf_implied_rating_score"] = Math.Clamp(0.55 + (seed % 15) * 0.02, 0.3, 0.95)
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
        return Task.FromResult(new ProviderHealthDto(ProviderName, false, true, 14, "Moody's Analytics EDF stub"));
    }

    private static ProviderFetchResult Failed(DataProviderFetchCommand command, string reason) =>
        new(command.RequestId, "Moodys-EDF-STUB", false, new Dictionary<string, double>(), reason, DateTimeOffset.UtcNow);
}
