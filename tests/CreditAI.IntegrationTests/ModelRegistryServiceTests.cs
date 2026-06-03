using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class ModelRegistryServiceTests
{
    [Fact]
    public async Task Approve_ShouldRetirePreviousApprovedInSameSegment()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var (registry, backtesting) = ModelRegistryTestHelper.CreateServices(db);

        var oldDraft = await ModelRegistryTestHelper.RegisterValidatedAndReadyAsync(db, ApplicantSegment.Consumer, "consumer-v1.0.0", CancellationToken.None);
        await registry.ApproveAsync(new ApproveModelCommand(oldDraft.Id, "supervisor@creditai.local", "first"), CancellationToken.None);

        var newDraft = await ModelRegistryTestHelper.RegisterValidatedAndReadyAsync(db, ApplicantSegment.Consumer, "consumer-v1.1.0", CancellationToken.None);
        var approved = await registry.ApproveAsync(new ApproveModelCommand(newDraft.Id, "supervisor@creditai.local", "second"), CancellationToken.None);

        Assert.Equal("APPROVED", approved.Status);

        var entries = await registry.GetEntriesAsync(ApplicantSegment.Consumer, CancellationToken.None);
        Assert.Contains(entries, x => x.ModelVersion == "consumer-v1.0.0" && x.Status == "RETIRED");
        Assert.Contains(entries, x => x.ModelVersion == "consumer-v1.1.0" && x.Status == "APPROVED");
    }

    [Fact]
    public async Task Approve_WithoutBacktest_ShouldFailMrmGate()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);

        var draft = await registry.RegisterDraftAsync(
            ModelRegistryTestHelper.CompliantDraftCommand(ApplicantSegment.Consumer, "consumer-v2.0.0"),
            CancellationToken.None);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            registry.ApproveAsync(new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "sem backtest"), CancellationToken.None));

        Assert.Contains("Gate MRM", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
