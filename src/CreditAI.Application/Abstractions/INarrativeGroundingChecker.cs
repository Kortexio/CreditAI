using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface INarrativeGroundingChecker
{
    bool IsGrounded(string narrative, ScoreResult score, CreditProposal proposal);
}
