namespace CreditAI.Application.Abstractions;

/// <summary>
/// Porta de adaptador para fontes externas (blueprint §9.2). Fontes regulatórias (ex.: CRC) usam gateways dedicados.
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
