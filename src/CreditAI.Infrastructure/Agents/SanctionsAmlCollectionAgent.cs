using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Agents;

public sealed class SanctionsAmlCollectionAgent : ICollectionAgent
{
    public string AgentName => "SanctionsAml";

    public IReadOnlyList<string> SupportedSegments { get; } =
        ["Consumer", "Sme", "Corporate"];

    public Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct)
    {
        var pepProxy = context.Purpose.Contains("pep", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        return Task.FromResult(new AgentData(
            AgentName,
            new Dictionary<string, double> { ["sanctions_screen_score"] = pepProxy > 0 ? 0.2 : 0.95 },
            DataQuality: 0.88,
            SourcesUsed: ["World-Check-STUB", "Citius-STUB"],
            Flags: pepProxy > 0 ? ["PEP_KEYWORD_IN_PURPOSE"] : []));
    }
}
