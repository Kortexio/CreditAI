using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class F1ComplianceTests
{
    [Fact]
    public async Task Intake_WithoutRequiredConsents_ShouldReject()
    {
        await using var db = CreateDb();
        var intake = new CreditRequestIntakeService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(() => intake.CreateAsync(
            new CreateCreditRequestCommand(
                Guid.NewGuid(),
                ApplicantType.Natural,
                ApplicantSegment.Consumer,
                10000,
                36,
                "teste consent",
                new CreditRequestConsents(CreditAssessment: false, RegulatoryCompliance: true)),
            CancellationToken.None));
    }

    [Fact]
    public async Task Intake_WithConsents_ShouldRecordConsentAudit()
    {
        await using var db = CreateDb();
        var intake = new CreditRequestIntakeService(db);

        var created = await intake.CreateAsync(
            new CreateCreditRequestCommand(
                Guid.NewGuid(),
                ApplicantType.Natural,
                ApplicantSegment.Consumer,
                10000,
                36,
                "teste consent ok",
                new CreditRequestConsents(true, true, true)),
            CancellationToken.None);

        var consentAudit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EntityId == created.Id && x.EventType == "CONSENT_RECORDED")
            .ToListAsync();

        Assert.Single(consentAudit);
        Assert.Contains("CreditAssessment", consentAudit[0].PayloadJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConsumerAdverseRecommendation_ShouldBlockDirectFinalize()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterValidatedAndReadyAsync(db, ApplicantSegment.Consumer, "consumer-v1.0.0", CancellationToken.None);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var draft = await db.ModelRegistryEntries.FirstAsync(x => x.ModelVersion == "consumer-v1.0.0");
        await registry.ApproveAsync(new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "ok"), CancellationToken.None);

        var intake = new CreditRequestIntakeService(db);
        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            85000,
            84,
            "stress alto consumo"), CancellationToken.None);

        var strictF1 = Options.Create(new F1ComplianceOptions { MaxPd12mConsumer = 0.01, MinReviewDurationMs = 5000 });
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry, f1Options: strictF1);
        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.Equal("AWAITING_HUMAN_REVIEW", snapshot.ProcessPhase);
        Assert.True(snapshot.Pd12m > 0.01);

        var packageService = new CreditDecisionPackageService(db);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => packageService.FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(
                created.Id,
                "analyst@creditai.local",
                "AUTO",
                "tentativa bypass",
                6000,
                false,
                true),
            CancellationToken.None));

        Assert.Contains("Art. 22", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SmeRequest_ShouldAllowDirectFinalize_WhenRecommendationApproved()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Legal,
            ApplicantSegment.Sme,
            50000,
            48,
            "expansao pme"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.Equal("PACKAGE_READY", snapshot.ProcessPhase);

        var finalized = await new CreditDecisionPackageService(db).FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(
                created.Id,
                "analyst@creditai.local",
                "AUTO",
                "decisao pme alinhada com motor",
                5000,
                OverrideFlag: false,
                UseAiRecommendationWhenAligned: true),
            CancellationToken.None);

        Assert.Equal(snapshot.AiRecommendation, finalized.Decision);
    }

    [Fact]
    public void ConsumerCreditF1Policy_ShouldDetectAdverseAndPdEscalation()
    {
        Assert.True(ConsumerCreditF1Policy.RequiresMandatoryHumanReview(
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            "CONDITIONAL",
            0.05,
            "LOW",
            maxPd12m: 0.12));

        Assert.True(ConsumerCreditF1Policy.RequiresMandatoryHumanReview(
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            "APPROVED",
            0.15,
            "LOW",
            maxPd12m: 0.12));

        Assert.False(ConsumerCreditF1Policy.RequiresMandatoryHumanReview(
            ApplicantType.Legal,
            ApplicantSegment.Sme,
            "CONDITIONAL",
            0.20,
            "HIGH",
            maxPd12m: 0.12));
    }

    private static CreditAiDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new CreditAiDbContext(options);
    }
}
