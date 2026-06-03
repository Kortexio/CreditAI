namespace CreditAI.Application.Abstractions;

/// <summary>
/// Regulatory CRC gateway. Consultations must never be cached (BdP regime).
/// </summary>
public interface ICrcGateway
{
    Task<CrcConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct);

    Task<CrcMonthlyReportResult> SubmitMonthlyReportAsync(CrcMonthlyReportCommand command, CancellationToken ct);

    Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct);
}

public sealed record CrcConsultationResult(
    Guid RequestId,
    bool HasActiveIncidents,
    int ActiveContracts,
    DateTimeOffset ConsultedAt,
    string SourceSystem
);

public sealed record CrcMonthlyReportCommand(
    int ReportYear,
    int ReportMonth,
    IReadOnlyList<CrcMonthlyReportEntry> Entries
);

public sealed record CrcMonthlyReportEntry(
    Guid RequestId,
    decimal ExposureAmount
);

public sealed record CrcMonthlyReportResult(
    string SubmissionReference,
    DateTimeOffset SubmittedAt,
    int EntryCount
);

public sealed class CrcConsultationUnavailableException : Exception
{
    public CrcConsultationUnavailableException(Guid requestId, string message, Exception? inner = null)
        : base(message, inner)
    {
        RequestId = requestId;
    }

    public Guid RequestId { get; }
}
