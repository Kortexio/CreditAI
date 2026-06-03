using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

/// <summary>
/// Motor challenger (sombra). Nunca substitui a decisão do modelo principal aprovado.
/// </summary>
public interface IChallengerScoringEngine
{
    ScoreResult Score(ScoringRequest request);
}
