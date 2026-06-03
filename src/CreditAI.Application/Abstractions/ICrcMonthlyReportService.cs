namespace CreditAI.Application.Abstractions;

public interface ICrcMonthlyReportService
{
    Task<CrcMonthlyReportResult> SubmitAsync(CrcMonthlyReportCommand command, CancellationToken ct);
}
