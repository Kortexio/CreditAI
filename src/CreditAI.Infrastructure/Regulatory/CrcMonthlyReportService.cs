using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Regulatory;

public sealed class CrcMonthlyReportService : ICrcMonthlyReportService
{
    private readonly ICrcGateway _crcGateway;
    private readonly CreditAiDbContext _dbContext;

    public CrcMonthlyReportService(ICrcGateway crcGateway, CreditAiDbContext dbContext)
    {
        _crcGateway = crcGateway;
        _dbContext = dbContext;
    }

    public async Task<CrcMonthlyReportResult> SubmitAsync(CrcMonthlyReportCommand command, CancellationToken ct)
    {
        var result = await _crcGateway.SubmitMonthlyReportAsync(command, ct);
        await AppendMonthlyReportAuditLogAsync(command, result, ct);
        await _dbContext.SaveChangesAsync(ct);
        return result;
    }

    private async Task AppendMonthlyReportAuditLogAsync(
        CrcMonthlyReportCommand command,
        CrcMonthlyReportResult result,
        CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            command.ReportYear,
            command.ReportMonth,
            result.SubmissionReference,
            result.SubmittedAt,
            result.EntryCount
        });

        await AuditLogChainHelper.AppendAsync(
            _dbContext,
            "CRC_MONTHLY_REPORT_SUBMITTED",
            "CrcMonthlyReport",
            Guid.Empty,
            payload,
            ct);
    }
}
