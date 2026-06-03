using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Agents;

public sealed class FinancialCollectionAgent : ICollectionAgent
{
    public string AgentName => "Financial";

    public IReadOnlyList<string> SupportedSegments { get; } =
        ["Consumer", "Sme", "Corporate"];

    public Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct)
    {
        var amountFactor = Math.Clamp((double)(context.AmountRequested / 500000m), 0.05, 1);
        var fields = new Dictionary<string, double>
        {
            ["revenue_proxy_index"] = Math.Clamp(1 - amountFactor * 0.4, 0.3, 0.95),
            ["cash_flow_stability"] = Math.Clamp(0.75 - amountFactor * 0.2, 0.4, 0.9)
        };

        return Task.FromResult(new AgentData(
            AgentName,
            fields,
            DataQuality: 0.78,
            SourcesUsed: ["Orbis-STUB", "SABI-STUB", "IES-STUB"],
            Flags: []));
    }
}
