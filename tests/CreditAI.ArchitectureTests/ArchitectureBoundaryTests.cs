using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Narrative;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Scoring;
using CreditAI.Application.Abstractions;
using NetArchTest.Rules;

namespace CreditAI.ArchitectureTests;

public sealed class ArchitectureBoundaryTests
{
    [Fact]
    public void Domain_ShouldNotDependOnApplicationOrInfrastructure()
    {
        var result = Types.InAssembly(typeof(FeatureVector).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("CreditAI.Application", "CreditAI.Infrastructure", "CreditAI.API", "CreditAI.Web")
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureApiOrWeb()
    {
        var result = Types.InAssembly(typeof(IScoringEngine).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("CreditAI.Infrastructure", "CreditAI.API", "CreditAI.Web")
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void Narrative_ShouldNotDependOnScoringImplementation()
    {
        var result = Types.InAssembly(typeof(GuardedNarrativeWriter).Assembly)
            .That()
            .ResideInNamespace("CreditAI.Infrastructure.Narrative")
            .ShouldNot()
            .HaveDependencyOn(typeof(SegmentAwareScoringEngine).Namespace!)
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void Narrative_ShouldNotDependOnCloudAiSdks()
    {
        var result = Types.InAssembly(typeof(GuardedNarrativeWriter).Assembly)
            .That()
            .ResideInNamespace("CreditAI.Infrastructure.Narrative")
            .ShouldNot()
            .HaveDependencyOnAny(
                "Azure.AI.OpenAI",
                "OpenAI",
                "Anthropic")
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void CrcGatewayImplementations_ShouldNotDependOnCacheLibraries()
    {
        var result = Types.InAssembly(typeof(StubCrcGateway).Assembly)
            .That()
            .ImplementInterface(typeof(ICrcGateway))
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.Extensions.Caching.Memory",
                "Microsoft.Extensions.Caching.Abstractions",
                "Microsoft.Extensions.Caching.StackExchangeRedis",
                "StackExchange.Redis")
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void NarrativeAbstractions_ShouldNotDependOnScoringEngine()
    {
        var result = Types.InAssembly(typeof(INarrativeWriter).Assembly)
            .That()
            .ResideInNamespace("CreditAI.Application.Abstractions")
            .And()
            .HaveNameStartingWith("INarrative")
            .ShouldNot()
            .HaveDependencyOn(nameof(IScoringEngine))
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void OpenBankingProvider_ShouldNotUseDistributedCache()
    {
        var result = Types.InAssembly(typeof(StubOpenBankingProvider).Assembly)
            .That()
            .HaveName(nameof(StubOpenBankingProvider))
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.Extensions.Caching.Memory",
                "Microsoft.Extensions.Caching.Abstractions",
                "Microsoft.Extensions.Caching.StackExchangeRedis",
                "StackExchange.Redis")
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void GuardedNarrativeWriter_ShouldNotDependOnScoringEngine()
    {
        var result = Types.InAssembly(typeof(GuardedNarrativeWriter).Assembly)
            .That()
            .HaveName(nameof(GuardedNarrativeWriter))
            .ShouldNot()
            .HaveDependencyOn(nameof(IScoringEngine))
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    [Fact]
    public void Scoring_ShouldNotDependOnNarrativeImplementation()
    {
        var result = Types.InAssembly(typeof(SegmentAwareScoringEngine).Assembly)
            .That()
            .ResideInNamespace("CreditAI.Infrastructure.Scoring")
            .ShouldNot()
            .HaveDependencyOn(typeof(GuardedNarrativeWriter).Namespace!)
            .GetResult();

        Assert.True(result.IsSuccessful, BuildFailureMessage(result));
    }

    private static string BuildFailureMessage(TestResult result)
    {
        if (result.IsSuccessful)
            return string.Empty;

        var failingTypes = result.FailingTypeNames?.Any() == true
            ? string.Join(", ", result.FailingTypeNames)
            : "(sem tipos detalhados)";

        return $"Regras de arquitetura violadas por: {failingTypes}";
    }
}
