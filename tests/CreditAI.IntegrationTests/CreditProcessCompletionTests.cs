using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.HumanReview;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class CreditProcessCompletionTests
{
    [Fact]
    public async Task FullProcess_WithoutHumanReview_ShouldPersistPackageAndFinalize()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Legal,
            ApplicantSegment.Sme,
            18000,
            48,
            "processo completo auto pme"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.NotNull(snapshot.ProposalId);
        Assert.Equal("PACKAGE_READY", snapshot.ProcessPhase);

        var packageService = new CreditDecisionPackageService(db);
        var finalized = await packageService.FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(
                created.Id,
                "analyst@creditai.local",
                "AUTO",
                "Decisao automatica alinhada com recomendacao do motor.",
                5000,
                OverrideFlag: false,
                UseAiRecommendationWhenAligned: true),
            CancellationToken.None);

        Assert.Equal(snapshot.AiRecommendation, finalized.Decision);

        var package = await packageService.GetProcessPackageAsync(created.Id, CancellationToken.None);
        Assert.NotNull(package);
        Assert.Equal("DECIDED", package!.ProcessPhase);
        Assert.NotNull(package.FinalDecisionId);
        Assert.True(package.ExplanationDelivered);

        var request = await db.CreditRequests.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(CreditRequestStatus.Decided.ToString().ToUpperInvariant(), request.Status);
    }

    [Fact]
    public async Task FullProcess_WithHumanReview_ShouldFinalizeAfterAnalystDecision()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        var humanReview = new HumanReviewService(
            db,
            pipeline,
            intake,
            new CreditDecisionPackageService(db));

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            22000,
            36,
            "processo completo humano"), CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await humanReview.EnqueueRequestAsync(
            new EnqueueHumanReviewRequestCommand(created.Id, "analyst@creditai.local"),
            CancellationToken.None);

        await humanReview.RegisterDecisionAsync(
            new RegisterHumanReviewDecisionCommand(
                created.Id,
                "analyst@creditai.local",
                "APPROVED",
                "Cliente com historico saudavel e documentacao completa.",
                120000,
                OverrideFlag: false),
            CancellationToken.None);

        var package = await new CreditDecisionPackageService(db).GetProcessPackageAsync(created.Id, CancellationToken.None);
        Assert.NotNull(package);
        Assert.Equal("DECIDED", package!.ProcessPhase);
        Assert.Equal("APPROVED", package.FinalDecision);

        Assert.False(await db.HumanReviewCases.AnyAsync(x => x.RequestId == created.Id));
        Assert.True(await db.CreditDecisions.AnyAsync(x => x.RequestId == created.Id));
        Assert.True(await db.ApplicantExplanations.AnyAsync());
    }

    private static CreditAiDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new CreditAiDbContext(options);
    }
}
