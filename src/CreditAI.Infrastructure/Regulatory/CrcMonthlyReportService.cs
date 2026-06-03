using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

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

        var prevHash = await _dbContext.AuditLogs
            .OrderByDescending(x => x.Id)
            .Select(x => x.RowHash)
            .FirstOrDefaultAsync(ct);

        var rowHash = ComputeHash($"{prevHash}|{payload}|CRC_MONTHLY_REPORT_SUBMITTED|{result.SubmissionReference}");

        _dbContext.AuditLogs.Add(new AuditLogEntity
        {
            EventAt = DateTimeOffset.UtcNow,
            EventType = "CRC_MONTHLY_REPORT_SUBMITTED",
            EntityType = "CrcMonthlyReport",
            EntityId = Guid.Empty,
            PayloadJson = payload,
            PrevHash = prevHash,
            RowHash = rowHash
        });
    }

    private static string ComputeHash(string content)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
