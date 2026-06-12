using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Ops;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Regulatory;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class OperationalHealthAndCirbeTests
{
    [Fact]
    public async Task OperationalHealth_ShouldReportCrcAndOpenBanking()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var health = new OperationalHealthService(
            new StubCrcGateway(db),
            new StubCirbeGateway(),
            [new StubOpenBankingProvider()]);

        var report = await health.GetReportAsync(CancellationToken.None);

        Assert.True(report.CrcAvailable);
        Assert.Contains(report.Providers, p => p.Name == "Yapily-STUB" && p.Healthy);
    }

    [Fact]
    public async Task CirbeExport_ShouldReturnApprovedExposures()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            Domain.Entities.ApplicantType.Natural,
            Domain.Entities.ApplicantSegment.Consumer,
            12000,
            36,
            "cirbe export"), CancellationToken.None);
        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(created.Id, "a@x", "APPROVED", "ok", 500, false, true),
            CancellationToken.None);

        var export = await new CirbeExportService(db).BuildExportAsync(
            new CirbeExportQuery(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)),
            CancellationToken.None);

        Assert.True(export.RecordCount >= 1);
        Assert.Equal("EUR", export.Records[0].Currency);
    }
}
