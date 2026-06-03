using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Scoring;

public sealed class SegmentAwareChallengerScoringEngine : IChallengerScoringEngine
{
    public ScoreResult Score(ScoringRequest request) =>
        SegmentScoringProfiles.Score(request, challenger: true);
}
