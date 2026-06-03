using CreditAI.Application.Compliance;

namespace CreditAI.UnitTests;

public sealed class AmlSolvencyCompliancePolicyTests
{
    [Fact]
    public void SanctionsHit_ShouldBlockPipeline()
    {
        Assert.True(AmlSolvencyCompliancePolicy.SanctionsBlockPipeline(true));
        Assert.False(AmlSolvencyCompliancePolicy.SanctionsBlockPipeline(false));
    }

    [Theory]
    [InlineData(true, "LOW", true)]
    [InlineData(false, "HIGH", true)]
    [InlineData(false, "LOW", false)]
    public void RequiresEnhancedDueDiligence_ShouldMatchPepOrHigh(bool pep, string rating, bool expected)
    {
        Assert.Equal(expected, AmlSolvencyCompliancePolicy.RequiresEnhancedDueDiligence(pep, rating));
    }

    [Fact]
    public void ResolveRiskRating_PepWithHighAmount_ShouldBeHigh()
    {
        var rating = AmlSolvencyCompliancePolicy.ResolveRiskRating(false, true, 60_000m);
        Assert.Equal("HIGH", rating);
    }
}
