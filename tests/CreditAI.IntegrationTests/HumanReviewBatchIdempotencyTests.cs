using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.HumanReview;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class HumanReviewBatchIdempotencyTests
{
    [Fact]
    public async Task RegisterBatchDecisionsAsync_WithSameBatchId_ShouldNotDuplicateDecisions()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var intake = new CreditRequestIntakeService(db);
        var service = PipelineTestFactory.CreateHumanReviewService(db);

        var req1 = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            30000,
            48,
            "teste 1"), CancellationToken.None);
        var req2 = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            42000,
            60,
            "teste 2"), CancellationToken.None);

        await service.EnqueueRequestAsync(new EnqueueHumanReviewRequestCommand(req1.Id, "analyst-a@creditai.local"), CancellationToken.None);
        await service.EnqueueRequestAsync(new EnqueueHumanReviewRequestCommand(req2.Id, "analyst-b@creditai.local"), CancellationToken.None);

        var batchId = Guid.NewGuid();
        var command = new RegisterBatchHumanReviewDecisionCommand(
            batchId,
            [req1.Id, req2.Id],
            "APPROVED",
            "teste idempotencia",
            15000,
            false);

        var firstRun = await service.RegisterBatchDecisionsAsync(command, CancellationToken.None);
        var secondRun = await service.RegisterBatchDecisionsAsync(command, CancellationToken.None);

        Assert.Equal(2, firstRun.Count);
        Assert.Equal(2, secondRun.Count);

        var persistedDecisions = await db.HumanReviewDecisions
            .AsNoTracking()
            .Where(x => x.BatchId == batchId)
            .ToListAsync();
        Assert.Equal(2, persistedDecisions.Count);

        var persistedBatchOps = await db.HumanReviewBatchOperations
            .AsNoTracking()
            .Where(x => x.BatchId == batchId)
            .ToListAsync();
        Assert.Single(persistedBatchOps);

        var remainingQueue = await db.HumanReviewCases.AsNoTracking().CountAsync();
        Assert.Equal(0, remainingQueue);
    }

    private sealed class StubPipeline : ICreditDecisionPipeline
    {
        public Task<CreditDecisionSnapshot> BuildDecisionSnapshotAsync(Guid requestId, CancellationToken ct)
        {
            return Task.FromResult(new CreditDecisionSnapshot(
                requestId,
                710,
                0.14,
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
