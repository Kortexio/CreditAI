using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.ModelRegistry;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

var repoRoot = FindRepoRoot(args) ?? Directory.GetCurrentDirectory();
var validator = new ModelCardValidator(new CliHostEnvironment(repoRoot));

var requiredProduction =
    new[]
    {
        SegmentModelVersions.ConsumerProduction,
        SegmentModelVersions.SmeProduction,
        SegmentModelVersions.CorporateProduction
    };

var errors = new List<string>();

foreach (var version in requiredProduction)
{
    try
    {
        validator.EnsureModelCardExists($"repo://ml/model_cards/{version}.md");
        Console.WriteLine($"OK model card producao: {version}");
    }
    catch (Exception ex)
    {
        errors.Add(ex.Message);
    }
}

var cardsDir = Path.Combine(repoRoot, "ml", "model_cards");
if (Directory.Exists(cardsDir))
{
    foreach (var file in Directory.EnumerateFiles(cardsDir, "*.md"))
    {
        if (Path.GetFileName(file).StartsWith("_", StringComparison.Ordinal))
            continue;

        var relative = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
        try
        {
            validator.EnsureModelCardExists($"repo://{relative}");
            Console.WriteLine($"OK {relative}");
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }
    }
}
else
{
    errors.Add($"Diretorio em falta: {cardsDir}");
}

if (errors.Count > 0)
{
    Console.Error.WriteLine("Gate MRM CI falhou:");
    foreach (var err in errors)
        Console.Error.WriteLine($"  - {err}");
    return 1;
}

Console.WriteLine("Gate MRM CI: todos os model cards validos.");
return 0;

static string? FindRepoRoot(string[] args)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (args[i] is "--repo" or "-r")
            return Path.GetFullPath(args[i + 1]);
    }

    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "CreditAI.sln")))
            return dir.FullName;
        dir = dir.Parent;
    }

    return null;
}

internal sealed class CliHostEnvironment : IHostEnvironment
{
    public CliHostEnvironment(string contentRoot) => ContentRootPath = contentRoot;

    public string EnvironmentName { get; set; } = "CI";
    public string ApplicationName { get; set; } = "CreditAI.MrmGate";
    public string ContentRootPath { get; set; }
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
