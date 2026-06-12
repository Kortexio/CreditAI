using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;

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

        var sources = new List<string>();
        MergeProviderMetrics(context, ManualDataSources.Orbis, fields, sources,
            ("revenue_proxy_index", "turnover_meur", 0.02),
            ("cash_flow_stability", "ebitda_margin", 1.0));
        MergeProviderMetrics(context, ManualDataSources.Sabi, fields, sources,
            ("cash_flow_stability", "current_ratio", 0.15),
            ("revenue_proxy_index", "net_worth_ratio", 0.2));
        MergeProviderMetrics(context, ManualDataSources.MoodysEdf, fields, sources,
            ("revenue_proxy_index", "edf_implied_rating_score", 0.5));

        if (sources.Count == 0)
            sources.AddRange(["Orbis-STUB", "SABI-STUB", "IES-STUB"]);

        return Task.FromResult(new AgentData(
            AgentName,
            fields,
            DataQuality: sources.Any(s => !s.Contains("STUB", StringComparison.OrdinalIgnoreCase)) ? 0.88 : 0.78,
            SourcesUsed: sources,
            Flags: []));
    }

    private static void MergeProviderMetrics(
        CollectionContext context,
        string sourceKey,
        Dictionary<string, double> fields,
        List<string> sources,
        params (string TargetField, string ProviderMetric, double Scale)[] mappings)
    {
        if (!context.ProviderMetricsBySource.TryGetValue(sourceKey, out var metrics))
            return;

        sources.Add(sourceKey);
        foreach (var (target, providerMetric, scale) in mappings)
        {
            if (!metrics.TryGetValue(providerMetric, out var value))
                continue;

            fields[target] = Math.Clamp(
                fields.GetValueOrDefault(target, 0.5) + value * scale,
                0.1,
                0.99);
        }
    }
}
