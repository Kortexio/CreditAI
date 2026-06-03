using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Aml;
using CreditAI.Infrastructure.ManualData;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class AmlScreeningServiceTests
{
    [Fact]
    public async Task ReportToUif_ShouldMarkCaseAsReported()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var service = new AmlScreeningService(db, new CreditAI.Infrastructure.Aml.StubWorldCheckScreeningClient(), new ManualDataEntryService(db));

        var screened = await service.ScreenAsync(
            new AmlScreeningCommand(
                Guid.NewGuid(),
                "Natural",
                "Consumer",
                5000,
                AmlScreeningMarkers.PepTest),
            CancellationToken.None);

        var reported = await service.ReportToUifAsync(
            new ReportAmlToUifCommand(screened.CaseId, "supervisor@creditai.local"),
            CancellationToken.None);

        Assert.True(reported.UifReported);
        Assert.False(string.IsNullOrWhiteSpace(reported.UifReportRef));

        var audit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "AML_UIF_REPORTED")
            .ToListAsync();
        Assert.Single(audit);
    }
}
