using Microsoft.Extensions.Hosting;

namespace CreditAI.Infrastructure.ModelRegistry;

public interface IModelCardValidator
{
    void EnsureModelCardExists(string modelCardUri);
}

/// <summary>
/// Validates versioned model cards under <c>ml/model_cards/</c> (repo:// or relative path).
/// </summary>
public sealed class ModelCardValidator : IModelCardValidator
{
    private readonly string _contentRoot;

    public ModelCardValidator(IHostEnvironment environment)
    {
        _contentRoot = FindRepoRoot(environment.ContentRootPath) ?? environment.ContentRootPath;
    }

    private static string? FindRepoRoot(string start)
    {
        var dir = new DirectoryInfo(start);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CreditAI.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }

        return null;
    }

    public void EnsureModelCardExists(string modelCardUri)
    {
        var path = ResolvePath(modelCardUri);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"MRM gate: model card not found at '{path}' (URI: {modelCardUri}).");
        }

        var content = File.ReadAllText(path);
        foreach (var aliases in RequiredSectionAliases)
        {
            if (!aliases.Any(section => content.Contains(section, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    $"MRM gate: model card '{path}' is missing required section '{aliases[0]}'.");
            }
        }
    }

    /// <summary>
    /// Each row is a set of acceptable heading aliases (English first; Portuguese kept for legacy cards).
    /// </summary>
    private static readonly string[][] RequiredSectionAliases =
    [
        ["## Purpose", "## Objetivo"],
        ["## Metrics", "## Metricas", "## Métricas"],
        ["## Fairness"],
        ["## Independent validation", "## Validacao independente", "## Validação independente"]
    ];

    private string ResolvePath(string modelCardUri)
    {
        if (modelCardUri.StartsWith("repo://", StringComparison.OrdinalIgnoreCase))
        {
            var relative = modelCardUri["repo://".Length..].Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(_contentRoot, relative);
        }

        if (modelCardUri.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            return modelCardUri["file://".Length..];

        if (Path.IsPathRooted(modelCardUri))
            return modelCardUri;

        return Path.GetFullPath(Path.Combine(_contentRoot, modelCardUri));
    }
}
