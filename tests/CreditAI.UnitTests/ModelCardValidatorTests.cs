using CreditAI.Infrastructure.ModelRegistry;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace CreditAI.UnitTests;

public sealed class ModelCardValidatorTests
{
    [Fact]
    public void EnsureModelCardExists_ValidRepoUri_ShouldPass()
    {
        var root = FindRepoRoot();
        Assert.NotNull(root);

        var validator = new ModelCardValidator(new TestHost(root));
        validator.EnsureModelCardExists("repo://ml/model_cards/consumer-v1.0.0.md");
    }

    [Fact]
    public void EnsureModelCardExists_MissingFile_ShouldThrow()
    {
        var root = FindRepoRoot();
        Assert.NotNull(root);

        var validator = new ModelCardValidator(new TestHost(root));
        var ex = Assert.Throws<InvalidOperationException>(() =>
            validator.EnsureModelCardExists("repo://ml/model_cards/does-not-exist-v9.9.9.md"));

        Assert.Contains("MRM gate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EnsureModelCardExists_MissingSection_ShouldThrow()
    {
        var temp = Path.Combine(Path.GetTempPath(), "creditai-mrm-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(temp, "ml", "model_cards"));
        var path = Path.Combine(temp, "ml", "model_cards", "bad.md");
        File.WriteAllText(path, "# Incomplete\n\n## Purpose\nonly one section");

        try
        {
            var validator = new ModelCardValidator(new TestHost(temp));
            var ex = Assert.Throws<InvalidOperationException>(() =>
                validator.EnsureModelCardExists("repo://ml/model_cards/bad.md"));

            Assert.Contains("missing required section", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(temp, recursive: true);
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

    private sealed class TestHost(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "CreditAI.UnitTests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
