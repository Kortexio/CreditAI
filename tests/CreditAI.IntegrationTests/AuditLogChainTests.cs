using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.HumanReview;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class AuditLogChainTests
{
    [Fact]
    public async Task HumanReviewAuditEvents_ShouldKeepHashChainIntegrity()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var intake = new CreditRequestIntakeService(db);
        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            30000,
            48,
            "teste"), CancellationToken.None);

        var service = PipelineTestFactory.CreateHumanReviewService(db);
        await service.EnqueueRequestAsync(
            new EnqueueHumanReviewRequestCommand(created.Id, "analyst-test@creditai.local"),
            CancellationToken.None);

        var queue = await service.GetQueueAsync(CancellationToken.None);
        var item = queue.First();

        await service.RegisterDecisionAsync(
            new RegisterHumanReviewDecisionCommand(
                item.RequestId,
                item.Reviewer,
                "APPROVED",
                "teste",
                1000,
                false),
            CancellationToken.None);
        await service.GetDecisionHistoryAsync(20, CancellationToken.None);

        var logs = db.AuditLogs.OrderBy(x => x.Id).ToList();
        Assert.True(logs.Count >= 3);
        Assert.Null(logs[0].PrevHash);

        for (var i = 1; i < logs.Count; i++)
            Assert.Equal(logs[i - 1].RowHash, logs[i].PrevHash);
    }

    private sealed class StubPipeline : ICreditDecisionPipeline
    {
        public Task<CreditDecisionSnapshot> BuildDecisionSnapshotAsync(Guid requestId, CancellationToken ct)
        {
            return Task.FromResult(new CreditDecisionSnapshot(
                requestId,
                720,
                0.12,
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
