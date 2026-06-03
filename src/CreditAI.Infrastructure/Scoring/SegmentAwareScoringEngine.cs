using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Scoring;

public sealed class SegmentAwareScoringEngine : IScoringEngine
{
    private readonly OnnxScoringService _onnx;

    public SegmentAwareScoringEngine(OnnxScoringService onnx)
    {
        _onnx = onnx;
    }

    public ScoreResult Score(ScoringRequest request)
    {
        if (_onnx.TryScoreProduction(request, out var onnxResult) && onnxResult is not null)
            return onnxResult;

        return SegmentScoringProfiles.Score(request, challenger: false);
    }
}
