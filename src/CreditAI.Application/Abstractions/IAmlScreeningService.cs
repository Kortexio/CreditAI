namespace CreditAI.Application.Abstractions;

public interface IAmlScreeningService
{
    Task<AmlScreeningResult> ScreenAsync(AmlScreeningCommand command, CancellationToken ct);

    Task<IReadOnlyList<AmlCaseDto>> GetCasesAsync(int take, CancellationToken ct);

    Task<AmlCaseDto?> GetCaseByRequestIdAsync(Guid requestId, CancellationToken ct);

    Task<AmlCaseDto> ReportToUifAsync(ReportAmlToUifCommand command, CancellationToken ct);
}

public static class AmlScreeningMarkers
{
    public const string SanctionsTest = "AML-SANCTIONS-TEST";
    public const string PepTest = "AML-PEP-TEST";
}

public sealed record AmlScreeningCommand(
    Guid RequestId,
    string ApplicantType,
    string Segment,
    decimal AmountRequested,
    string Purpose
);

public sealed record AmlScreeningResult(
    Guid CaseId,
    Guid RequestId,
    string RiskRating,
    bool SanctionsHit,
    bool PepFlag,
    bool PipelineBlocked,
    IReadOnlyDictionary<string, string> ScreeningRefs
);

public sealed record ReportAmlToUifCommand(Guid CaseId, string ReportedBy);

public sealed record AmlCaseDto(
    Guid Id,
    Guid RequestId,
    string RiskRating,
    bool SanctionsHit,
    bool PepFlag,
    bool UifReported,
    string? UifReportRef,
    DateTimeOffset CreatedAt
);
