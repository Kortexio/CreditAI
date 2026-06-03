namespace CreditAI.Application.Abstractions;

/// <summary>
/// Exportação formato CIRBE (extensão ibérica — blueprint F5 / §17).
/// </summary>
public interface ICirbeExportService
{
    Task<CirbeExportDto> BuildExportAsync(CirbeExportQuery query, CancellationToken ct);
}

public sealed record CirbeExportQuery(
    DateTimeOffset? From,
    DateTimeOffset? To,
    Guid? TenantId = null
);

public sealed record CirbeExportDto(
    DateTimeOffset GeneratedAt,
    string FormatVersion,
    int RecordCount,
    IReadOnlyList<CirbeExposureRecordDto> Records
);

public sealed record CirbeExposureRecordDto(
    string SubjectRef,
    string Segment,
    decimal ExposureAmount,
    string Currency,
    string RiskClass,
    DateTimeOffset ReferenceDate,
    string InstitutionCode
);
