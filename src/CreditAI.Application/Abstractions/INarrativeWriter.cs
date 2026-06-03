using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface INarrativeWriter
{
    Task<NarrativeWriteResult> WriteDossierAsync(
        ScoreResult score,
        CreditProposal proposal,
        CancellationToken ct);
}
