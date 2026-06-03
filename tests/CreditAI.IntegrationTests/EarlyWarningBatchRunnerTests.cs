using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Monitoring;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class EarlyWarningBatchRunnerTests
{
    [Fact]
    public async Task RunBatch_ShouldEvaluateDecidedRequestsWithoutRecentSignals()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var requestId = await SeedDecidedWithEwiMarkerAsync(db);

        var runner = new EarlyWarningBatchRunner(
            db,
            new PostConcessionMonitoringService(db, []),
            Options.Create(new EarlyWarningBatchOptions { BatchSize = 10, LookbackDays = 30 }),
            NullLogger<EarlyWarningBatchRunner>.Instance);

        var processed = await runner.RunBatchAsync(CancellationToken.None);

        Assert.True(processed >= 1);
        var signals = await db.EarlyWarningSignals.AsNoTracking().Where(x => x.RequestId == requestId).ToListAsync();
        Assert.NotEmpty(signals);
    }

    private static async Task<Guid> SeedDecidedWithEwiMarkerAsync(CreditAiDbContext db)
    {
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
            EarlyWarningMarkers.PaymentDelay30), CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(created.Id, "a@x", "APPROVED", "ok", 400, false, true),
            CancellationToken.None);

        return created.Id;
    }
}
