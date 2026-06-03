using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Regulatory;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class ModelPromotionAndExplanationTests
{
    [Fact]
    public async Task Backtest_WithCompliantMetrics_ShouldPassAndMarkValidated()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var (registry, backtesting) = ModelRegistryTestHelper.CreateServices(db);

        var draft = await registry.RegisterDraftAsync(
            ModelRegistryTestHelper.CompliantDraftCommand(ApplicantSegment.Consumer, "consumer-v3.0.0"),
            CancellationToken.None);

        var report = await backtesting.RunBacktestAsync(
            new RunModelBacktestCommand(draft.Id, "modelrisk@creditai.local"),
            CancellationToken.None);

        Assert.True(report.Pass);

        var entity = await db.ModelRegistryEntries.AsNoTracking().SingleAsync(x => x.Id == draft.Id);
        Assert.Equal("VALIDATED", entity.Status);
    }

    [Fact]
    public async Task GetExplanation_AfterProcessComplete_ShouldReturnArt22Factors()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var context = new CreditAiDbContext(options);
        var intake = new CreditRequestIntakeService(context);

        await ModelRegistryTestHelper.RegisterValidatedAndReadyAsync(context, ApplicantSegment.Consumer, "consumer-v1.0.0", CancellationToken.None);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(context);
        var draft = await context.ModelRegistryEntries.FirstAsync(x => x.ModelVersion == "consumer-v1.0.0");
        await registry.ApproveAsync(new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "ok"), CancellationToken.None);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            12000,
            36,
            "explicacao art22"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(context, intake);
        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        await new CreditDecisionPackageService(context).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(
                created.Id,
                "analyst@creditai.local",
                "AUTO",
                "Decisao automatica para teste de explicacao.",
                3000,
                false,
                true),
            CancellationToken.None);

        var explanation = await new ApplicantExplanationService(context).GetByRequestIdAsync(created.Id, CancellationToken.None);

        Assert.NotNull(explanation);
        Assert.NotEmpty(explanation!.MainFactors);
        Assert.False(string.IsNullOrWhiteSpace(explanation.RightToContest));
        Assert.NotNull(explanation.DeliveredAt);
    }
}
