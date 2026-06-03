using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.ModelRegistry;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace CreditAI.IntegrationTests;

/// <summary>
/// Checklist F2 — Model Risk Management (registry, model cards, gate MRM, ONNX).
/// </summary>
public sealed class F2CompletionTests
{
    [Theory]
    [InlineData(SegmentModelVersions.ConsumerProduction)]
    [InlineData(SegmentModelVersions.SmeProduction)]
    [InlineData(SegmentModelVersions.CorporateProduction)]
    public void ProductionModelCards_ShouldExistInRepo(string version)
    {
        var root = FindRepoRoot();
        Assert.NotNull(root);

        var validator = new ModelCardValidator(new RepoHost(root));
        validator.EnsureModelCardExists($"repo://ml/model_cards/{version}.md");
    }

    [Fact]
    public async Task Approve_WithMissingModelCardFile_ShouldFailMrmGate()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var (registry, backtesting) = ModelRegistryTestHelper.CreateServices(db);

        var draft = await registry.RegisterDraftAsync(
            new RegisterModelDraftCommand(
                ApplicantSegment.Consumer,
                "ghost-v0.0.1",
                "teste",
                "modelrisk@creditai.local",
                "repo://ml/model_cards/ghost-v0.0.1.md",
                ModelRegistryTestHelper.CompliantMetrics,
                true,
                "validator@creditai.local"),
            CancellationToken.None);

        await backtesting.RunBacktestAsync(
            new RunModelBacktestCommand(draft.Id, "modelrisk@creditai.local"),
            CancellationToken.None);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            registry.ApproveAsync(
                new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "sem card"),
                CancellationToken.None));

        Assert.Contains("model card", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ModelCardsDirectory_ShouldContainAllSegmentProductionVersions()
    {
        var root = FindRepoRoot();
        Assert.NotNull(root);

        var dir = Path.Combine(root, "ml", "model_cards");
        Assert.True(Directory.Exists(dir));

        foreach (var version in new[]
                 {
                     SegmentModelVersions.ConsumerProduction,
                     SegmentModelVersions.SmeProduction,
                     SegmentModelVersions.CorporateProduction
                 })
        {
            Assert.True(File.Exists(Path.Combine(dir, $"{version}.md")), $"Em falta: {version}.md");
        }
    }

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

    private sealed class RepoHost(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "CreditAI.IntegrationTests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
