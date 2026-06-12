using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;

namespace CreditAI.Infrastructure.Agents;

public sealed class SanctionsAmlCollectionAgent : ICollectionAgent
{
    public string AgentName => "SanctionsAml";

    public IReadOnlyList<string> SupportedSegments { get; } =
        ["Consumer", "Sme", "Corporate"];

    public Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct)
    {
        var pepProxy = context.Purpose.Contains("pep", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        var sanctionsScore = pepProxy > 0 ? 0.2 : 0.95;
        var sources = new List<string> { "World-Check" };
        var flags = new List<string>();

        if (context.ProviderMetricsBySource.TryGetValue(ManualDataSources.Esg, out var esg))
        {
            sources.Add("ESG");
            if (esg.TryGetValue("esg_risk_score", out var esgRisk))
                sanctionsScore = Math.Clamp(sanctionsScore - esgRisk * 0.25, 0.1, 0.95);
            if (esg.TryGetValue("esg_controversy_index", out var controversy) && controversy > 0.3)
                pepProxy = 1;
        }

        if (context.ProviderMetricsBySource.TryGetValue(ManualDataSources.Citius, out var citius))
        {
            sources.Add("Citius");
            if (citius.TryGetValue("insolvency_proceedings_count", out var insolvencyCount) && insolvencyCount > 0)
            {
                sanctionsScore = Math.Clamp(sanctionsScore - (insolvencyCount * 0.15), 0.1, 0.95);
                flags.Add("ACTIVE_INSOLVENCY_PROCEEDINGS");
            }
            if (citius.TryGetValue("active_enforcement_count", out var enforcementCount) && enforcementCount > 0)
            {
                sanctionsScore = Math.Clamp(sanctionsScore - (enforcementCount * 0.10), 0.1, 0.95);
                flags.Add("ACTIVE_ENFORCEMENT_ACTIONS");
            }
            if (citius.TryGetValue("has_criminal_records", out var criminalRecords) && criminalRecords > 0)
            {
                sanctionsScore = Math.Clamp(sanctionsScore - 0.30, 0.05, 0.95);
                flags.Add("CRIMINAL_RECORDS_FOUND");
            }
        }

        if (pepProxy > 0)
            flags.Add("PEP_KEYWORD_IN_PURPOSE");

        return Task.FromResult(new AgentData(
            AgentName,
            new Dictionary<string, double> { ["sanctions_screen_score"] = sanctionsScore },
            DataQuality: 0.88,
            SourcesUsed: sources,
            Flags: flags));
    }
}
