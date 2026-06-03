namespace CreditAI.Application.Abstractions;

public interface IUifGoAmlExportService
{
    Task<UifGoAmlExportResult> ExportCaseAsync(Guid amlCaseId, CancellationToken ct);
}

public sealed record UifGoAmlExportResult(
    Guid AmlCaseId,
    string FileName,
    string ContentType,
    byte[] Content,
    string ReferenceId);
