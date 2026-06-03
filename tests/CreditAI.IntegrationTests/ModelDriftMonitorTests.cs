using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Scoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class ModelDriftMonitorTests
{
    [Fact]
    public void CalculatePsi_WithIdenticalDistributions_ShouldBeNearZero()
    {
        var uniform = Enumerable.Repeat(0.2, 5).ToList();
        var psi = PopulationStabilityCalculator.CalculatePsi(uniform, uniform);
        Assert.True(psi < 0.01);
    }

    [Fact]
    public async Task RecordAndEvaluate_WithSkewedWindow_ShouldTriggerPsiAlert()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var monitor = new ModelDriftMonitorService(
            db,
            Options.Create(new ModelRiskOptions
            {
                PsiAlertThreshold = 0.10,
                PdDivergenceThreshold = 0.99,
                MinObservationsForPsi = 5,
                RollingWindowSize = 10
            }));

        var engine = new SegmentAwareScoringEngine(PipelineTestFactory.CreateOnnxScoring());
        var challenger = new SegmentAwareChallengerScoringEngine();

        for (var i = 0; i < 6; i++)
        {
            var features = new FeatureVector(new Dictionary<string, double>
            {
                ["debt_ratio"] = 0.15,
                ["income_stability"] = 0.85,
                ["external_incidents_12m"] = 0
            })
            {
                SnapshotHash = $"seed-{i}"
            };

            var scoring = new ScoringRequest(features, ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction);
            var primary = engine.Score(scoring);
            var shadow = challenger.Score(scoring);
            await monitor.RecordAndEvaluateAsync(
                new ModelDriftEvaluationCommand(Guid.NewGuid(), ApplicantSegment.Consumer, features, primary, shadow),
                CancellationToken.None);
        }

        var outlierFeatures = new FeatureVector(new Dictionary<string, double>
        {
            ["debt_ratio"] = 0.88,
            ["income_stability"] = 0.35,
            ["external_incidents_12m"] = 3
        })
        {
            SnapshotHash = "outlier"
        };

        var outlierScoring = new ScoringRequest(outlierFeatures, ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction);
        var outlierPrimary = engine.Score(outlierScoring);
        var outlierChallenger = challenger.Score(outlierScoring);
        var result = await monitor.RecordAndEvaluateAsync(
            new ModelDriftEvaluationCommand(Guid.NewGuid(), ApplicantSegment.Consumer, outlierFeatures, outlierPrimary, outlierChallenger),
            CancellationToken.None);

        Assert.True(result.PsiAlertTriggered);
        Assert.True(result.RequiresHumanReview);

        var alerts = await db.ModelDriftAlerts.AsNoTracking().ToListAsync();
        Assert.NotEmpty(alerts);
    }
}
