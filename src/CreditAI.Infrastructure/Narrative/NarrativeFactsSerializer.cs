using System.Text.Json;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Narrative;

internal static class NarrativeFactsSerializer
{
    public static string ToJson(ScoreResult score, CreditProposal proposal) =>
        JsonSerializer.Serialize(new
        {
            Segmento = NarrativeCompliancePolicy.DescribeSegmentFromModelVersion(score.ModelVersion),
            score.ScorePoints,
            Pd12m = score.Pd12m,
            RiskClass = score.RiskClass.ToString(),
            score.ModelVersion,
            ReasonCodes = score.ReasonCodes.Select(r => new { r.Code, r.Description, r.Weight }),
            Proposal = new
            {
                proposal.SuggestedLimit,
                proposal.TermMonths,
                proposal.RateSpreadBps,
                proposal.DecisionRecommendation
            }
        });
}
