using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Agents;

public sealed class IncomeCollectionAgent : ICollectionAgent
{
    public string AgentName => "Income";

    public IReadOnlyList<string> SupportedSegments { get; } = ["Consumer"];

    public Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct)
    {
        var incomeProxy = Math.Clamp(1 - (double)(context.AmountRequested / 120000m) * 0.3, 0.35, 0.95);
        return Task.FromResult(new AgentData(
            AgentName,
            new Dictionary<string, double>
            {
                ["declared_income_index"] = incomeProxy,
                ["expense_burden_proxy"] = Math.Clamp((double)(context.AmountRequested / 80000m), 0.1, 0.85)
            },
            DataQuality: 0.75,
            SourcesUsed: ["OpenBanking-STUB", "IRS-STUB"],
            Flags: []));
    }
}
