using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.HumanReview;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class HumanReviewBatchConcurrencyTests
{
    [Fact]
    public async Task RegisterBatchDecisionsAsync_WhenConcurrentSameBatchId_ShouldRemainIdempotent()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var setupDb = new CreditAiDbContext(options))
        {
            await setupDb.Database.EnsureCreatedAsync();
        }

        var batchId = Guid.NewGuid();
        Guid requestA;
        Guid requestB;
        await using (var seedDb = new CreditAiDbContext(options))
        {
            var intake = new CreditRequestIntakeService(seedDb);
            var service = PipelineTestFactory.CreateHumanReviewService(seedDb);

            var req1 = await intake.CreateAsync(new CreateCreditRequestCommand(
                Guid.NewGuid(), ApplicantType.Natural, ApplicantSegment.Consumer, 30000, 48, "a"), CancellationToken.None);
            var req2 = await intake.CreateAsync(new CreateCreditRequestCommand(
                Guid.NewGuid(), ApplicantType.Natural, ApplicantSegment.Consumer, 40000, 60, "b"), CancellationToken.None);
            requestA = req1.Id;
            requestB = req2.Id;

            await service.EnqueueRequestAsync(new EnqueueHumanReviewRequestCommand(req1.Id, "analyst-a@creditai.local"), CancellationToken.None);
            await service.EnqueueRequestAsync(new EnqueueHumanReviewRequestCommand(req2.Id, "analyst-b@creditai.local"), CancellationToken.None);
        }

        await using var db1 = new CreditAiDbContext(options);
        await using var db2 = new CreditAiDbContext(options);
        var intake1 = new CreditRequestIntakeService(db1);
        var intake2 = new CreditRequestIntakeService(db2);
        var service1 = PipelineTestFactory.CreateHumanReviewService(db1);
        var service2 = PipelineTestFactory.CreateHumanReviewService(db2);

        var command = new RegisterBatchHumanReviewDecisionCommand(
            batchId,
            [requestA, requestB],
            "APPROVED",
            "concurrency test",
            12000,
            false);

        var task1 = service1.RegisterBatchDecisionsAsync(command, CancellationToken.None);
        var task2 = service2.RegisterBatchDecisionsAsync(command, CancellationToken.None);

        var results = await Task.WhenAll(task1, task2);

        Assert.Equal(2, results[0].Count);
        Assert.Equal(2, results[1].Count);

        await using var assertDb = new CreditAiDbContext(options);
        var decisionCount = await assertDb.HumanReviewDecisions.CountAsync(x => x.BatchId == batchId);
        var batchCount = await assertDb.HumanReviewBatchOperations.CountAsync(x => x.BatchId == batchId);
        Assert.Equal(2, decisionCount);
        Assert.Equal(1, batchCount);
    }

    private sealed class StubPipeline : ICreditDecisionPipeline
    {
        public Task<CreditDecisionSnapshot> BuildDecisionSnapshotAsync(Guid requestId, CancellationToken ct)
        {
            return Task.FromResult(new CreditDecisionSnapshot(
                requestId,
                700,
                0.15,
                "MEDIUM",
                "test-v1",
                ["ratio"],
                "narrativa",
                true,
                "LOW",
                true,
                false,
                0.30m,
                2.0m,
                true,
                Guid.NewGuid(),
                Guid.NewGuid(),
                "APPROVED",
                "PACKAGE_READY",
                null, null, null, null, false));
        }
    }
}
