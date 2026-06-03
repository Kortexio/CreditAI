using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Regulatory;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class CrcMonthlyReportTests
{
    [Fact]
    public async Task SubmitMonthlyReport_ShouldCallGateway_AndAppendAuditEvent()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var service = new CrcMonthlyReportService(new StubCrcGateway(db), db);

        var requestId = Guid.NewGuid();
        var result = await service.SubmitAsync(
            new CrcMonthlyReportCommand(
                2026,
                6,
                [new CrcMonthlyReportEntry(requestId, 15000)]),
            CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(result.SubmissionReference));
        Assert.Equal(1, result.EntryCount);

        var audit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "CRC_MONTHLY_REPORT_SUBMITTED")
            .ToListAsync();

        Assert.Single(audit);
    }
}
