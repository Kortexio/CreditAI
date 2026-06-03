using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface IScoringEngine
{
    ScoreResult Score(ScoringRequest request);
}
