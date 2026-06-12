using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Agents;

namespace CreditAI.IntegrationTests;

public sealed class CollectionAgentOrchestratorTests
{
    [Fact]
    public async Task CollectAllAsync_ForConsumer_ShouldMergeAgentFields()
    {
        var orchestrator = new CollectionAgentOrchestrator(
        [
            new BehavioralCollectionAgent(),
            new FinancialCollectionAgent(),
            new SanctionsAmlCollectionAgent(),
            new IncomeCollectionAgent()
        ]);

        var context = new CollectionContext(
            Guid.NewGuid(),
            "Consumer",
            "Natural",
            25000m,
            48,
            "Credito pessoal",
            new CrcConsultationResult(Guid.NewGuid(), false, 1, DateTimeOffset.UtcNow, "CRC-STUB"),
            new Dictionary<string, IReadOnlyDictionary<string, double>>());

        var result = await orchestrator.CollectAllAsync(context, CancellationToken.None);

        Assert.Contains(result.Agents, a => a.AgentName == "Behavioral");
        Assert.Contains(result.Agents, a => a.AgentName == "Income");
        Assert.True(result.MergedFields.Count >= 3);
        Assert.True(result.AggregateDataQuality > 0.5);
    }
}
