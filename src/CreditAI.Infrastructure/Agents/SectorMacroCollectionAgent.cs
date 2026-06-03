using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Agents;

public sealed class SectorMacroCollectionAgent : ICollectionAgent
{
    public string AgentName => "SectorMacro";

    public IReadOnlyList<string> SupportedSegments { get; } = ["Sme", "Corporate"];

    public Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct)
    {
        var sectorStress = Math.Clamp(0.25 + (Math.Abs(context.RequestId.GetHashCode()) % 6) * 0.05, 0.2, 0.6);
        return Task.FromResult(new AgentData(
            AgentName,
            new Dictionary<string, double> { ["sector_stress_index"] = sectorStress },
            DataQuality: 0.7,
            SourcesUsed: ["INE-STUB", "BdP-STUB"],
            Flags: sectorStress > 0.45 ? ["SECTOR_STRESS_ELEVATED"] : []));
    }
}
