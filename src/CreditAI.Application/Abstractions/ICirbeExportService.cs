namespace CreditAI.Application.Abstractions;

/// <summary>
/// CIRBE format export (F5 Iberian expansion).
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
