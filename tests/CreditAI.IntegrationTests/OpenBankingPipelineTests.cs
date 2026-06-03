using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Solvency;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class OpenBankingPipelineTests
{
    [Fact]
    public async Task ConsumerPipeline_WithOpenBanking_ShouldAuditFetchAndUseVerifiedIncome()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var intake = new CreditRequestIntakeService(db);
        await ModelRegistryTestHelper.RegisterValidatedAndReadyAsync(db, ApplicantSegment.Consumer, "consumer-v1.0.0", CancellationToken.None);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var draft = await db.ModelRegistryEntries.FirstAsync(x => x.ModelVersion == "consumer-v1.0.0");
        await registry.ApproveAsync(new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "ok"), CancellationToken.None);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            15000,
            48,
            "open banking test"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake);
        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        var providerAudits = await db.AuditLogs
            .AsNoTracking()
            .Where(x => x.EntityId == created.Id && x.EventType == "PROVIDER_FETCHED")
            .ToListAsync();
        Assert.Contains(providerAudits, x => x.PayloadJson.Contains("Yapily-STUB", StringComparison.OrdinalIgnoreCase));

        var solvency = await new DeterministicSolvencyAssessor(db).GetByRequestIdAsync(created.Id, CancellationToken.None);
        Assert.NotNull(solvency);
        Assert.Contains("open banking", solvency!.MethodNotes, StringComparison.OrdinalIgnoreCase);
    }
}
