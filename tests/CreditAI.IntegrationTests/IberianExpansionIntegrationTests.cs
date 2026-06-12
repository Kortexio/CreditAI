using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class IberianExpansionIntegrationTests
{
    [Fact]
    public async Task Pipeline_SpainWithExpansionEnabled_ShouldAuditCirbeConsulted()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(
            db,
            intake,
            modelRegistry: registry,
            iberianOptions: Options.Create(new IberianExpansionOptions { EnableSpainExpansion = true }));

        var created = await intake.CreateAsync(
            new CreateCreditRequestCommand(
                Guid.NewGuid(),
                ApplicantType.Legal,
                ApplicantSegment.Sme,
                120_000m,
                36,
                "Credito comercial",
                new CreditRequestConsents(true, true),
                SubjectTaxId: "B12345678",
                ApplicantMarket: ApplicantMarket.Spain),
            CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        var cirbeAudit = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.EventType == "CIRBE_CONSULTED" && x.EntityId == created.Id);
        Assert.Contains("CIRBE", cirbeAudit.PayloadJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Pipeline_SpainWithoutExpansion_ShouldReject()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var intake = new CreditRequestIntakeService(db);
        var pipeline = PipelineTestFactory.Create(
            db,
            intake,
            iberianOptions: Options.Create(new IberianExpansionOptions { EnableSpainExpansion = false }));

        var created = await intake.CreateAsync(
            new CreateCreditRequestCommand(
                Guid.NewGuid(),
                ApplicantType.Legal,
                ApplicantSegment.Sme,
                80_000m,
                24,
                "Expansao Espanha",
                ApplicantMarket: ApplicantMarket.Spain),
            CancellationToken.None);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None));

        Assert.Contains("EnableSpainExpansion", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
