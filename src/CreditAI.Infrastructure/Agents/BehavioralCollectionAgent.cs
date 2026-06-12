using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Agents;

public sealed class BehavioralCollectionAgent : ICollectionAgent
{
    public string AgentName => "Behavioral";

    public IReadOnlyList<string> SupportedSegments { get; } =
        ["Consumer", "Sme", "Corporate"];

    public Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct)
    {
        var incidents = context.RegulatoryCreditResult?.HasActiveIncidents == true ? 1 : 0;
        var contracts = context.RegulatoryCreditResult?.ActiveContracts ?? 0;
        var fields = new Dictionary<string, double>
        {
            ["crc_active_contracts"] = contracts,
            ["behavioral_incident_score"] = incidents > 0 ? 0.35 : 0.85
        };

        var flags = incidents > 0
            ? new List<string> { "CRC_INCIDENT_DETECTED" }
            : new List<string>();

        return Task.FromResult(new AgentData(
            AgentName,
            fields,
            DataQuality: context.RegulatoryCreditResult is null ? 0.4 : 0.92,
            SourcesUsed: [context.RegulatoryCreditResult?.SourceSystem ?? "REGULATORY-STUB"],
            Flags: flags));
    }
}
