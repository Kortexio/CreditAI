using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Narrative;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class F4CompletionTests
{
    [Theory]
    [InlineData(ApplicantSegment.Consumer, ApplicantType.Natural, SegmentModelVersions.ConsumerProduction)]
    [InlineData(ApplicantSegment.Sme, ApplicantType.Legal, SegmentModelVersions.SmeProduction)]
    [InlineData(ApplicantSegment.Corporate, ApplicantType.Legal, SegmentModelVersions.CorporateProduction)]
    public async Task Pipeline_PerSegment_ShouldProduceGroundedNarrativeAndCorrectModel(
        ApplicantSegment segment,
        ApplicantType applicantType,
        string expectedModel)
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);

        var amount = segment == ApplicantSegment.Corporate ? 200_000m : 35_000m;
        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            applicantType,
            segment,
            amount,
            48,
            $"f4 {segment}"), CancellationToken.None);

        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.Equal(expectedModel, snapshot.ModelVersion);
        Assert.True(snapshot.NarrativeGrounded);
        Assert.False(string.IsNullOrWhiteSpace(snapshot.Narrative));
        Assert.Contains(
            NarrativeCompliancePolicy.DescribeSegmentFromModelVersion(expectedModel),
            snapshot.Narrative,
            StringComparison.OrdinalIgnoreCase);

        var proposal = await db.CreditProposals.AsNoTracking()
            .SingleAsync(x => x.RequestId == created.Id);
        Assert.True(proposal.NarrativeGrounded);
        Assert.False(string.IsNullOrWhiteSpace(proposal.NarrativeDossier));
    }

    [Fact]
    public async Task Pipeline_SmeWithOpenBanking_ShouldUseVerifiedIncomeInSolvency()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Legal,
            ApplicantSegment.Sme,
            45_000,
            48,
            "f4 sme open banking"), CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        var obAudit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EntityId == created.Id && x.EventType == "PROVIDER_FETCHED")
            .ToListAsync();
        Assert.Contains(obAudit, x => x.PayloadJson.Contains("Yapily", StringComparison.OrdinalIgnoreCase));

        var solvency = await db.SolvencyAssessments.AsNoTracking()
            .SingleAsync(x => x.RequestId == created.Id);
        Assert.Contains("open banking", solvency.MethodNotes, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GuardedWriter_UngroundedLlm_ShouldNotProducePersistableText()
    {
        var writer = new GuardedNarrativeWriter(
            new UngroundedLlmStub(),
            new NumericNarrativeGroundingChecker(),
            Options.Create(new LlmOptions { Enabled = true, MaxGroundingRetries = 0 }),
            Options.Create(new ContextMemoryOptions()));

        var score = new ScoreResult(
            680,
            0.14,
            RiskClass.Medium,
            [new ReasonCode("RC-1", "factor", 10)],
            new Dictionary<string, double>(),
            SegmentModelVersions.SmeProduction,
            "hash");

        var result = await writer.WriteDossierAsync(
            score,
            new CreditProposal(30_000, 48, 300, "CONDITIONAL"),
            CancellationToken.None);

        Assert.False(result.IsGrounded);
        Assert.Equal(string.Empty, NarrativeCompliancePolicy.PersistableNarrativeText(result.Narrative, result.IsGrounded));
    }

    private static CreditAiDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new CreditAiDbContext(options);
    }

    private sealed class UngroundedLlmStub : INarrativeLlmClient
    {
        public Task<NarrativeLlmResponse?> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken ct, LlmRequestOptions? options = null) =>
            Task.FromResult<NarrativeLlmResponse?>(
                new NarrativeLlmResponse("Limite fantasma 9999999 EUR e PD inventada 0.99.", "stub"));
    }
}
