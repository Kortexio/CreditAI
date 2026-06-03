using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class PipelineChallengerTests
{
    [Fact]
    public async Task BuildDecisionSnapshot_ShouldPersistChallengerPdOnCreditScore()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        await ModelRegistryTestHelper.RegisterValidatedAndReadyAsync(
            db, ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction, CancellationToken.None);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var draft = await db.ModelRegistryEntries.FirstAsync(x => x.ModelVersion == SegmentModelVersions.ConsumerProduction);
        await registry.ApproveAsync(new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "ok"), CancellationToken.None);

        var intake = new CreditRequestIntakeService(db);
        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            15000,
            36,
            "challenger persist test"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.Equal("consumer-challenger-v1.0.0", snapshot.ChallengerModelVersion);
        Assert.NotNull(snapshot.ChallengerPd12m);
        Assert.True(snapshot.PdDivergence >= 0);

        var score = await db.CreditScores.AsNoTracking().SingleAsync(x => x.RequestId == created.Id);
        Assert.Equal("consumer-challenger-v1.0.0", score.ChallengerVersion);
        Assert.NotNull(score.ChallengerPd12m);
    }
}
