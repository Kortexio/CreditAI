using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Scoring;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class MultiSegmentScoringTests
{
    [Theory]
    [InlineData(ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction)]
    [InlineData(ApplicantSegment.Sme, SegmentModelVersions.SmeProduction)]
    [InlineData(ApplicantSegment.Corporate, SegmentModelVersions.CorporateProduction)]
    public async Task Pipeline_PerSegment_ShouldUseApprovedModelVersion(ApplicantSegment segment, string expectedVersion)
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);

        var intake = new CreditRequestIntakeService(db);
        var applicantType = segment == ApplicantSegment.Consumer
            ? ApplicantType.Natural
            : ApplicantType.Legal;

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            applicantType,
            segment,
            segment == ApplicantSegment.Corporate ? 250000 : 40000,
            48,
            $"pedido {segment}"), CancellationToken.None);

        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.Equal(expectedVersion, snapshot.ModelVersion);
        Assert.True(snapshot.NarrativeGrounded);
        Assert.False(string.IsNullOrWhiteSpace(snapshot.Narrative));
    }

    [Fact]
    public void SegmentEngine_Sme_ShouldIncludeLeverageInShap()
    {
        var features = new FeatureVector(new Dictionary<string, double>
        {
            ["debt_ratio"] = 0.4,
            ["income_stability"] = 0.7,
            ["external_incidents_12m"] = 1,
            ["leverage_ratio"] = 0.55,
            ["sector_risk"] = 0.35
        });

        var onnx = new OnnxScoringService(
            Microsoft.Extensions.Options.Options.Create(new OnnxScoringOptions { UseSimulatorWhenArtifactMissing = true, Enabled = true }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<OnnxScoringService>.Instance);
        var result = new SegmentAwareScoringEngine(onnx).Score(
            new ScoringRequest(features, ApplicantSegment.Sme, SegmentModelVersions.SmeProduction));

        Assert.Equal(SegmentModelVersions.SmeProduction, result.ModelVersion);
        Assert.True(result.Shap.ContainsKey("leverage_ratio"));
    }
}
