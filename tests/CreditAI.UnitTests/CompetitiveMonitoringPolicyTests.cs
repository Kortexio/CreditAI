using CreditAI.Application.Compliance;

namespace CreditAI.UnitTests;

public sealed class CompetitiveMonitoringPolicyTests
{
    [Fact]
    public void RequiresWatchlistEntry_OneHigh_ShouldBeTrue()
    {
        Assert.True(CompetitiveMonitoringPolicy.RequiresWatchlistEntry(["HIGH"]));
    }

    [Fact]
    public void RequiresWatchlistEntry_TwoMedium_ShouldBeTrue()
    {
        Assert.True(CompetitiveMonitoringPolicy.RequiresWatchlistEntry(["MEDIUM", "MEDIUM"]));
    }

    [Fact]
    public void RequiresWatchlistEntry_OneLow_ShouldBeFalse()
    {
        Assert.False(CompetitiveMonitoringPolicy.RequiresWatchlistEntry(["LOW"]));
    }

    [Theory]
    [InlineData(0.49, true)]
    [InlineData(0.5, false)]
    public void OpenBankingIncomeIndicatesStress_ShouldUseThreshold(decimal index, bool stressed)
    {
        Assert.Equal(stressed, CompetitiveMonitoringPolicy.OpenBankingIncomeIndicatesStress(index));
    }

    [Fact]
    public void CirbeFormatVersion_ShouldMatchStubContract()
    {
        Assert.Equal("CIRBE-STUB-1.0", CompetitiveMonitoringPolicy.CirbeFormatVersion);
    }
}
