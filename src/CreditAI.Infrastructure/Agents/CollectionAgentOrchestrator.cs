using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Agents;

public sealed class CollectionAgentOrchestrator : ICollectionAgentOrchestrator
{
    private readonly IReadOnlyList<ICollectionAgent> _agents;

    public CollectionAgentOrchestrator(IEnumerable<ICollectionAgent> agents) =>
        _agents = agents.ToList();

    public async Task<AgentCollectionResult> CollectAllAsync(CollectionContext context, CancellationToken ct)
    {
        var results = new List<AgentData>();
        foreach (var agent in _agents)
        {
            if (!agent.SupportedSegments.Contains(context.Segment, StringComparer.OrdinalIgnoreCase))
                continue;

            results.Add(await agent.CollectAsync(context, ct));
        }

        var merged = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        foreach (var agent in results)
        {
            foreach (var field in agent.NormalizedFields)
                merged[field.Key] = field.Value;
        }

        var quality = results.Count == 0
            ? 0
            : results.Average(a => a.DataQuality);

        return new AgentCollectionResult(results, merged, quality);
    }
}
