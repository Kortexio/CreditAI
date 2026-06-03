using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.ModelRegistry;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CreditAI.UnitTests;

public sealed class ModelPromotionGateTests
{
    [Fact]
    public void ValidateForProduction_WithoutModelCardUri_ShouldThrow()
    {
        var gate = CreateGate();
        var entity = new ModelRegistryEntryEntity
        {
            ModelCardUri = "",
            FairnessPassed = true,
            IndependentValidatedBy = "validator@creditai.local",
            MetricsJson = ModelPromotionGate.SerializeMetrics(new ModelMetricsDto(0.78, 0.56, 0.12, 0.08, 0.05))
        };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            gate.ValidateForProduction(entity, PassBacktest()));

        Assert.Contains("model card URI", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ValidateForProduction_WithValidCardAndBacktest_ShouldPass()
    {
        var root = FindRepoRoot();
        Assert.NotNull(root);

        var gate = CreateGate(root);
        var entity = new ModelRegistryEntryEntity
        {
            ModelCardUri = "repo://ml/model_cards/consumer-v1.0.0.md",
            FairnessPassed = true,
            IndependentValidatedBy = "validator@creditai.local",
            MetricsJson = ModelPromotionGate.SerializeMetrics(new ModelMetricsDto(0.78, 0.56, 0.12, 0.08, 0.05))
        };

        gate.ValidateForProduction(entity, PassBacktest());
    }

    private static ModelPromotionGate CreateGate(string? repoRoot = null)
    {
        var root = repoRoot ?? FindRepoRoot() ?? throw new InvalidOperationException("Repo root nao encontrado.");
        var thresholds = Options.Create(new ModelPromotionThresholds());
        return new ModelPromotionGate(thresholds, new ModelCardValidator(new TestHost(root)));
    }

    private static ModelBacktestReportEntity PassBacktest() =>
        new() { Pass = true };

    private static string? FindRepoRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CreditAI.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }

        return null;
    }

    private sealed class TestHost(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "CreditAI.UnitTests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
