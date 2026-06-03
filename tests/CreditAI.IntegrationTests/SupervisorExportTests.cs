using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Regulatory;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class SupervisorExportTests
{
    [Fact]
    public async Task BuildExport_ShouldIncludeDecisionSummaries()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        await SeedOneDecisionAsync(db);

        var export = await new SupervisorExportService(db).BuildExportAsync(
            new SupervisorExportQuery(DateTimeOffset.UtcNow.AddDays(-7), DateTimeOffset.UtcNow.AddDays(1)),
            CancellationToken.None);

        Assert.True(export.DecisionsCount >= 1);
        Assert.NotEmpty(export.Decisions);
    }

    private static async Task SeedOneDecisionAsync(CreditAiDbContext db)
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
            8000,
            24,
            "credito consumo export"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake);
        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(created.Id, "a@x", "APPROVED", "ok", 500, false, true),
            CancellationToken.None);
    }
}
