using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Agents;

namespace CreditAI.IntegrationTests;

public sealed class CitiusManualDataIntegrationTests
{
    [Fact]
    public async Task SanctionsAmlAgent_WithCitiusData_ShouldReduceSanctionsScore()
    {
        var agent = new SanctionsAmlCollectionAgent();

        var providerMetrics = new Dictionary<string, IReadOnlyDictionary<string, double>>
        {
            [ManualDataSources.Citius] = new Dictionary<string, double>
            {
                ["insolvency_proceedings_count"] = 1,
                ["active_enforcement_count"] = 2,
                ["total_debt_amount_eur"] = 50000,
                ["has_criminal_records"] = 0
            }
        };

        var context = new CollectionContext(
            Guid.NewGuid(),
            "Sme",
            "Company",
            100000m,
            36,
            "Business loan",
            new CrcConsultationResult(Guid.NewGuid(), false, 0, DateTimeOffset.UtcNow, "CRC-STUB"),
            providerMetrics);

        var result = await agent.CollectAsync(context, CancellationToken.None);

        Assert.Equal("SanctionsAml", result.AgentName);
        Assert.True(result.NormalizedFields.ContainsKey("sanctions_screen_score"));
        
        var sanctionsScore = result.NormalizedFields["sanctions_screen_score"];
        Assert.True(sanctionsScore < 0.95, "Sanctions score should be reduced due to insolvency and enforcement");
        
        Assert.Contains("Citius", result.SourcesUsed);
        Assert.Contains("ACTIVE_INSOLVENCY_PROCEEDINGS", result.Flags);
        Assert.Contains("ACTIVE_ENFORCEMENT_ACTIONS", result.Flags);
    }

    [Fact]
    public async Task SanctionsAmlAgent_WithCitiusCriminalRecords_ShouldSignificantlyReduceScore()
    {
        var agent = new SanctionsAmlCollectionAgent();

        var providerMetrics = new Dictionary<string, IReadOnlyDictionary<string, double>>
        {
            [ManualDataSources.Citius] = new Dictionary<string, double>
            {
                ["insolvency_proceedings_count"] = 0,
                ["active_enforcement_count"] = 0,
                ["has_criminal_records"] = 1
            }
        };

        var context = new CollectionContext(
            Guid.NewGuid(),
            "Corporate",
            "Company",
            500000m,
            60,
            "Corporate facility",
            new CrcConsultationResult(Guid.NewGuid(), false, 0, DateTimeOffset.UtcNow, "CRC-STUB"),
            providerMetrics);

        var result = await agent.CollectAsync(context, CancellationToken.None);

        var sanctionsScore = result.NormalizedFields["sanctions_screen_score"];
        Assert.True(sanctionsScore < 0.70, "Sanctions score should be significantly reduced due to criminal records");
        Assert.Contains("CRIMINAL_RECORDS_FOUND", result.Flags);
    }

    [Fact]
    public async Task SanctionsAmlAgent_WithoutCitiusData_ShouldNotIncludeCitiusSource()
    {
        var agent = new SanctionsAmlCollectionAgent();

        var context = new CollectionContext(
            Guid.NewGuid(),
            "Sme",
            "Company",
            100000m,
            36,
            "Business loan",
            new CrcConsultationResult(Guid.NewGuid(), false, 0, DateTimeOffset.UtcNow, "CRC-STUB"),
            new Dictionary<string, IReadOnlyDictionary<string, double>>());

        var result = await agent.CollectAsync(context, CancellationToken.None);

        Assert.DoesNotContain("Citius", result.SourcesUsed);
        Assert.DoesNotContain("ACTIVE_INSOLVENCY_PROCEEDINGS", result.Flags);
        Assert.DoesNotContain("ACTIVE_ENFORCEMENT_ACTIONS", result.Flags);
        Assert.DoesNotContain("CRIMINAL_RECORDS_FOUND", result.Flags);
    }

    [Fact]
    public void ManualDataEntryPolicy_ShouldIncludeCitiusForSmeAndCorporate()
    {
        var smeSources = ManualDataEntryPolicy.ApplicableSources(ApplicantSegment.Sme);
        var corporateSources = ManualDataEntryPolicy.ApplicableSources(ApplicantSegment.Corporate);
        var consumerSources = ManualDataEntryPolicy.ApplicableSources(ApplicantSegment.Consumer);

        Assert.Contains(ManualDataSources.Citius, smeSources);
        Assert.Contains(ManualDataSources.Citius, corporateSources);
        Assert.DoesNotContain(ManualDataSources.Citius, consumerSources);
    }

    [Fact]
    public void ManualDataEntryPolicy_CitiusFieldDefinitions_ShouldBeCorrect()
    {
        var fields = ManualDataEntryPolicy.FieldDefinitions(ManualDataSources.Citius);

        Assert.Equal(4, fields.Count);
        Assert.Contains(fields, f => f.Key == "insolvency_proceedings_count" && f.Required);
        Assert.Contains(fields, f => f.Key == "active_enforcement_count" && f.Required);
        Assert.Contains(fields, f => f.Key == "total_debt_amount_eur" && !f.Required);
        Assert.Contains(fields, f => f.Key == "has_criminal_records" && !f.Required);
    }
}
