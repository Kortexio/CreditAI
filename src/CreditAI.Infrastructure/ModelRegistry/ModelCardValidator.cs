using Microsoft.Extensions.Hosting;

namespace CreditAI.Infrastructure.ModelRegistry;

public interface IModelCardValidator
{
    void EnsureModelCardExists(string modelCardUri);
}

/// <summary>
/// Valida model cards versionados em <c>ml/model_cards/</c> (repo:// ou caminho relativo).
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
                $"Gate MRM: model card nao encontrado em '{path}' (URI: {modelCardUri}).");
        }

        var content = File.ReadAllText(path);
        foreach (var section in RequiredSections)
        {
            if (!content.Contains(section, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Gate MRM: model card '{path}' em falta secao obrigatoria '{section}'.");
            }
        }
    }

    private static readonly string[] RequiredSections =
    [
        "## Objetivo",
        "## Metricas",
        "## Fairness",
        "## Validacao independente"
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
