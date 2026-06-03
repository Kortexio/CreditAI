using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Monitoring;
using CreditAI.Infrastructure.Ops;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Regulatory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class F5CompletionTests
{
    [Fact]
    public async Task PostConcessionFlow_ShouldPopulateWatchlistDashboardAndSupervisorExport()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            12_000,
            36,
            $"f5 ewi {EarlyWarningMarkers.PaymentDelay30}"),
            CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(created.Id, "analyst@creditai.local", "APPROVED", "ok", 500, false, true),
            CancellationToken.None);

        var monitor = new PostConcessionMonitoringService(db, [new StubOpenBankingProvider()]);
        var ewi = await monitor.EvaluatePostConcessionAsync(created.Id, CancellationToken.None);

        Assert.True(ewi.AddedToWatchlist);
        Assert.True(ewi.EscalatedToHumanReview);
        Assert.True(CompetitiveMonitoringPolicy.RequiresWatchlistEntry(ewi.Signals.Select(s => s.Severity)));

        var kpis = await new RiskDashboardService(db).GetKpisAsync(null, CancellationToken.None);
        Assert.True(kpis.WatchlistActive >= 1);
        Assert.True(kpis.EwiSignalsLast7Days >= 1);

        var supervisor = await new SupervisorExportService(db).BuildExportAsync(
            new SupervisorExportQuery(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)),
            CancellationToken.None);
        Assert.True(supervisor.DecisionsCount >= 1);
        Assert.True(supervisor.EarlyWarningSignalsCount >= 1);
        Assert.True(supervisor.WatchlistActiveCount >= 1);

        var audit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == CompetitiveMonitoringPolicy.AuditSupervisorExportBuilt)
            .ToListAsync();
        Assert.NotEmpty(audit);
    }

    [Fact]
    public async Task CirbeExport_ShouldUsePolicyFormatAndAudit()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            8000,
            24,
            "f5 cirbe"),
            CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(created.Id, "a@x", "APPROVED", "ok", 400, false, true),
            CancellationToken.None);

        var export = await new CirbeExportService(db).BuildExportAsync(
            new CirbeExportQuery(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1)),
            CancellationToken.None);

        Assert.Equal(CompetitiveMonitoringPolicy.CirbeFormatVersion, export.FormatVersion);
        Assert.True(export.RecordCount >= 1);
        Assert.Equal(CompetitiveMonitoringPolicy.CirbeInstitutionCode, export.Records[0].InstitutionCode);

        var audit = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.EventType == CompetitiveMonitoringPolicy.AuditCirbeExportBuilt);
        Assert.Contains(export.FormatVersion, audit.PayloadJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EarlyWarningBatch_ShouldProcessDecidedRequests()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            9000,
            24,
            EarlyWarningMarkers.PaymentDelay30),
            CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(created.Id, "a@x", "APPROVED", "ok", 400, false, true),
            CancellationToken.None);

        var runner = new EarlyWarningBatchRunner(
            db,
            new PostConcessionMonitoringService(db, []),
            Options.Create(new EarlyWarningBatchOptions { BatchSize = 5, LookbackDays = 30 }),
            NullLogger<EarlyWarningBatchRunner>.Instance);

        var processed = await runner.RunBatchAsync(CancellationToken.None);
        Assert.True(processed >= 1);
    }

    private static CreditAiDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new CreditAiDbContext(options);
    }
}
