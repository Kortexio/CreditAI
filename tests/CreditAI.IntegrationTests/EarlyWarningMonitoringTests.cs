using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Monitoring;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Providers;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class EarlyWarningMonitoringTests
{
    [Fact]
    public async Task Evaluate_WithPaymentDelayMarker_ShouldAddWatchlistAndEscalate()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var requestId = await SeedDecidedRequestAsync(
            db,
            $"credito consumo {EarlyWarningMarkers.PaymentDelay30}");

        var monitor = new PostConcessionMonitoringService(db, [new StubOpenBankingProvider()]);
        var result = await monitor.EvaluatePostConcessionAsync(requestId, CancellationToken.None);

        Assert.True(result.AddedToWatchlist);
        Assert.True(result.EscalatedToHumanReview);
        Assert.Contains(result.Signals, s => s.SignalType == "PAYMENT_DELAY");

        var watchlist = await db.WatchlistEntries.AsNoTracking().Where(x => x.RequestId == requestId).ToListAsync();
        Assert.NotEmpty(watchlist);

        var audit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EntityId == requestId)
            .ToListAsync();
        Assert.Contains(audit, x => x.EventType == "EWI_SIGNALS_DETECTED");
    }

    [Fact]
    public async Task Evaluate_SecondRun_ShouldNotDuplicateSignalTypes()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var requestId = await SeedDecidedRequestAsync(db, EarlyWarningMarkers.PaymentDelay30);

        var monitor = new PostConcessionMonitoringService(db, []);
        await monitor.EvaluatePostConcessionAsync(requestId, CancellationToken.None);
        var second = await monitor.EvaluatePostConcessionAsync(requestId, CancellationToken.None);

        var paymentSignals = second.Signals.Count(s => s.SignalType == "PAYMENT_DELAY");
        Assert.Equal(1, paymentSignals);
    }

    private static async Task<Guid> SeedDecidedRequestAsync(CreditAiDbContext db, string purpose)
    {
        var intake = new CreditRequestIntakeService(db);
        await ModelRegistryTestHelper.RegisterValidatedAndReadyAsync(db, ApplicantSegment.Consumer, "consumer-v1.0.0", CancellationToken.None);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var draft = await db.ModelRegistryEntries.FirstAsync(x => x.ModelVersion == "consumer-v1.0.0");
        await registry.ApproveAsync(new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "ok"), CancellationToken.None);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            10000,
            36,
            purpose), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake);
        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(
                created.Id,
                "analyst@creditai.local",
                "APPROVED",
                "Decisao para teste EWI.",
                1200,
                false,
                true),
            CancellationToken.None);

        return created.Id;
    }
}
