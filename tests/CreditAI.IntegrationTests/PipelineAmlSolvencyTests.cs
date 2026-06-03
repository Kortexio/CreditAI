using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class PipelineAmlSolvencyTests
{
    [Fact]
    public async Task BuildDecisionSnapshot_ShouldIncludeAmlAndSolvencyMetrics()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            15000,
            36,
            "pipeline aml solvency"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.True(snapshot.AmlSanctionsClear);
        Assert.Contains(snapshot.AmlRiskRating, new[] { "LOW", "MEDIUM", "HIGH" });
        Assert.NotNull(snapshot.Dsti);
        Assert.NotNull(snapshot.Lti);
        Assert.NotNull(snapshot.StressTestPassed);

        var amlCase = await db.AmlCases.AsNoTracking().SingleAsync(x => x.RequestId == created.Id);
        Assert.False(amlCase.SanctionsHit);

        var solvency = await db.SolvencyAssessments.AsNoTracking().SingleAsync(x => x.RequestId == created.Id);
        Assert.True(solvency.StressPass);

        var amlAudit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "AML_SCREENED" && x.EntityId == created.Id)
            .ToListAsync();
        Assert.Single(amlAudit);

        var solvencyAudit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "SOLVENCY_ASSESSED" && x.EntityId == created.Id)
            .ToListAsync();
        Assert.Single(solvencyAudit);
    }

    [Fact]
    public async Task BuildDecisionSnapshot_WhenSanctionsHit_ShouldBlockAndEscalateAml()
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
            10000,
            24,
            AmlScreeningMarkers.SanctionsTest), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None));

        Assert.Contains("sanc", ex.Message, StringComparison.OrdinalIgnoreCase);

        var amlCase = await db.AmlCases.AsNoTracking().SingleAsync(x => x.RequestId == created.Id);
        Assert.True(amlCase.SanctionsHit);

        var reviewCase = await db.HumanReviewCases.AsNoTracking().SingleAsync(x => x.RequestId == created.Id);
        Assert.Equal("BLOCKED", reviewCase.RiskClass);

        var blockedAudit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "AML_SANCTIONS_BLOCKED" && x.EntityId == created.Id)
            .ToListAsync();
        Assert.Single(blockedAudit);
    }

    [Fact]
    public async Task BuildDecisionSnapshot_WhenStressFails_ShouldEscalateHumanReview()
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
            12000,
            36,
            SolvencyAssessmentMarkers.StressFailTest), CancellationToken.None);

        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.False(snapshot.StressTestPassed);

        var request = await db.CreditRequests.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(CreditRequestStatus.HumanReview.ToString().ToUpperInvariant(), request.Status);

        var stressAudit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "SOLVENCY_STRESS_REVIEW" && x.EntityId == created.Id)
            .ToListAsync();
        Assert.Single(stressAudit);
    }
}
