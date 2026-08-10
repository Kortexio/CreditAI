using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;

namespace CreditAI.UnitTests;

public sealed class NarrativeCompliancePolicyTests
{
    [Fact]
    public void PersistableNarrativeText_WhenNotGrounded_ShouldBeEmpty()
    {
        Assert.Equal(string.Empty, NarrativeCompliancePolicy.PersistableNarrativeText("texto llm", false));
    }

    [Fact]
    public void PersistableNarrativeText_WhenGrounded_ShouldKeepText()
    {
        Assert.Equal("dossier ok", NarrativeCompliancePolicy.PersistableNarrativeText("dossier ok", true));
    }

    [Theory]
    [InlineData(ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction)]
    [InlineData(ApplicantSegment.Sme, SegmentModelVersions.SmeProduction)]
    [InlineData(ApplicantSegment.Corporate, SegmentModelVersions.CorporateProduction)]
    public void ExpectedProductionModelVersion_ShouldMatchSegment(
        ApplicantSegment segment,
        string expected)
    {
        Assert.Equal(expected, NarrativeCompliancePolicy.ExpectedProductionModelVersion(segment));
    }

    [Theory]
    [InlineData(ApplicantSegment.Consumer, true)]
    [InlineData(ApplicantSegment.Sme, true)]
    [InlineData(ApplicantSegment.Corporate, false)]
    public void OpenBankingAppliesToSegment_ShouldMatchSegmentRules(ApplicantSegment segment, bool applies)
    {
        Assert.Equal(applies, NarrativeCompliancePolicy.OpenBankingAppliesToSegment(segment));
    }
}
