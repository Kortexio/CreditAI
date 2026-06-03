using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Agents;

public sealed class LegalStructureCollectionAgent : ICollectionAgent
{
    public string AgentName => "LegalStructure";

    public IReadOnlyList<string> SupportedSegments { get; } = ["Sme", "Corporate"];

    public Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct)
    {
        var hash = Math.Abs(context.RequestId.GetHashCode()) % 10;
        var fields = new Dictionary<string, double>
        {
            ["group_complexity_index"] = Math.Clamp(0.2 + hash * 0.05, 0.2, 0.7),
            ["ubo_depth_levels"] = hash % 4 + 1
        };

        return Task.FromResult(new AgentData(
            AgentName,
            fields,
            DataQuality: 0.72,
            SourcesUsed: ["Orbis-UBO-STUB", "RNPC-STUB"],
            Flags: hash > 7 ? ["COMPLEX_GROUP_STRUCTURE"] : []));
    }
}
