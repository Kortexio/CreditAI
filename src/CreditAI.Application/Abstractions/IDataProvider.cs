namespace CreditAI.Application.Abstractions;

/// <summary>
/// Adapter port for external data sources. Regulatory sources (e.g. CRC) use dedicated gateways.
/// </summary>
public interface IDataProvider
{
    string ProviderName { get; }

    bool IsRegulatorySource { get; }

    IReadOnlyList<string> SupportedSegments { get; }

    Task<ProviderFetchResult> FetchAsync(DataProviderFetchCommand command, CancellationToken ct);

    Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct);
}

public sealed record DataProviderFetchCommand(
    Guid RequestId,
    string SubjectRef,
    string Segment,
    string ApplicantType,
    string? Purpose = null
);

public sealed record ProviderFetchResult(
    Guid RequestId,
    string ProviderName,
    bool Success,
    IReadOnlyDictionary<string, double> Metrics,
    string? FailureReason,
    DateTimeOffset FetchedAt
);
