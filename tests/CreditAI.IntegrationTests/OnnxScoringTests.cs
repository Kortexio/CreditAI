using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Scoring;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class OnnxScoringTests
{
    [Fact]
    public void Score_WithSimulatorEnabled_ShouldReturnOnnxReasonCodes()
    {
        var onnx = new OnnxScoringService(
            Options.Create(new OnnxScoringOptions
            {
                Enabled = true,
                UseSimulatorWhenArtifactMissing = true
            }),
            NullLogger<OnnxScoringService>.Instance);

        var engine = new SegmentAwareScoringEngine(onnx);
        var features = new FeatureVector(new Dictionary<string, double>
        {
            ["debt_ratio"] = 0.35,
            ["income_stability"] = 0.75,
            ["external_incidents_12m"] = 1
        });

        var result = engine.Score(new ScoringRequest(
            features,
            ApplicantSegment.Consumer,
            SegmentModelVersions.ConsumerProduction));

        Assert.StartsWith("ONNX-", result.ReasonCodes[0].Code, StringComparison.Ordinal);
    }

    [Fact]
    public void Score_WhenOnnxDisabled_ShouldUseDeterministicProfile()
    {
        var onnx = new OnnxScoringService(
            Options.Create(new OnnxScoringOptions { Enabled = false }),
            NullLogger<OnnxScoringService>.Instance);

        var engine = new SegmentAwareScoringEngine(onnx);
        var features = new FeatureVector(new Dictionary<string, double>
        {
            ["debt_ratio"] = 0.35,
            ["income_stability"] = 0.75,
            ["external_incidents_12m"] = 1
        });

        var result = engine.Score(new ScoringRequest(features, ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction));

        Assert.StartsWith("RC-", result.ReasonCodes[0].Code, StringComparison.Ordinal);
    }
}
