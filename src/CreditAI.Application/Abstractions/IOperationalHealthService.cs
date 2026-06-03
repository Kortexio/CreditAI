namespace CreditAI.Application.Abstractions;

public interface IOperationalHealthService
{
    Task<OperationalHealthReportDto> GetReportAsync(CancellationToken ct);
}

public sealed record OperationalHealthReportDto(
    DateTimeOffset CheckedAt,
    bool CrcAvailable,
    IReadOnlyList<ProviderHealthDto> Providers
);

public sealed record ProviderHealthDto(
    string Name,
    bool IsRegulatorySource,
    bool Healthy,
    int? LatencyMs,
    string? Detail
);
