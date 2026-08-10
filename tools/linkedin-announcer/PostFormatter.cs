using System.Text;
using System.Text.RegularExpressions;

namespace LinkedInAnnouncer;

public static partial class PostFormatter
{
    private const int MaxLength = 2800;

    private static readonly string[] Hooks =
    [
        "Credit decisions with an immutable audit trail.",
        "Deterministic scoring. AI only writes the narrative.",
        "On-prem credit AI — CRC/CIRBE ready, GDPR human-in-the-loop.",
        "F1–F5 compliance built into the pipeline, not bolted on.",
        "Score with models. Explain with grounded local LLM text."
    ];

    public static string FormatReleasePost(string tagName, string releaseBody, string repoUrl, string? hook = null)
    {
        hook ??= Hooks[Math.Abs(tagName.GetHashCode(StringComparison.Ordinal)) % Hooks.Length];
        var notesUrl = $"{repoUrl.TrimEnd('/')}/releases/tag/{tagName}";
        var why = SummarizeBody(releaseBody);
        var hashtags = "#dotnet #fintech #creditrisk #opensource #AI #GDPR #AML";

        var sb = new StringBuilder();
        sb.AppendLine(hook);
        sb.AppendLine();
        sb.AppendLine($"CreditAI {tagName} is out — public beta.");
        if (!string.IsNullOrWhiteSpace(why))
        {
            sb.AppendLine(why);
        }
        else
        {
            sb.AppendLine("On-prem credit decisioning: deterministic ML, grounded narrative, immutable audit.");
        }
        sb.AppendLine();
        sb.AppendLine($"Try it: {notesUrl}");
        sb.AppendLine();
        sb.Append(hashtags);

        var text = sb.ToString();
        if (text.Length <= MaxLength)
            return text;

        var reserve = hashtags.Length + notesUrl.Length + 40;
        var keep = Math.Max(0, MaxLength - reserve);
        return text[..keep].TrimEnd() + "…\n\nTry it: " + notesUrl + "\n\n" + hashtags;
    }

    private static string SummarizeBody(string releaseBody)
    {
        if (string.IsNullOrWhiteSpace(releaseBody))
            return string.Empty;

        var lines = releaseBody
            .Replace("\r\n", "\n")
            .Split('\n')
            .Select(l => l.TrimEnd())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(CleanMarkdownLine)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Where(l => !IsNoiseLine(l))
            .Take(2)
            .ToList();

        if (lines.Count == 0)
            return string.Empty;

        var joined = string.Join(' ', lines.Select(l => l.TrimStart('•', ' ').Trim()));
        if (joined.Length > 220)
            joined = joined[..217].TrimEnd() + "…";
        return joined;
    }

    private static bool IsNoiseLine(string line)
    {
        var lower = line.ToLowerInvariant();
        if (lower.StartsWith("try it", StringComparison.Ordinal))
            return true;
        if (lower.StartsWith("repo:", StringComparison.Ordinal))
            return true;
        if (lower.StartsWith("full notes", StringComparison.Ordinal))
            return true;
        if (lower.Contains("http://", StringComparison.Ordinal) || lower.Contains("https://", StringComparison.Ordinal))
            return true;
        if (lower is "what's in this beta" or "what shipped" or "notes" or "release notes")
            return true;
        if (lower.StartsWith("creditai public beta", StringComparison.Ordinal))
            return true;
        if (lower.StartsWith("creditai v", StringComparison.Ordinal))
            return true;
        if (line.StartsWith('•'))
            return true;
        return false;
    }

    private static string CleanMarkdownLine(string line)
    {
        line = HeadingRegex().Replace(line, "");
        line = LinkRegex().Replace(line, "$1");
        line = BoldRegex().Replace(line, "$1");
        line = InlineCodeRegex().Replace(line, "$1");
        if (line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal))
            line = "• " + line[2..];
        return line.Trim();
    }

    [GeneratedRegex(@"^#{1,6}\s+")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]+\)")]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex BoldRegex();

    [GeneratedRegex(@"`([^`]+)`")]
    private static partial Regex InlineCodeRegex();
}
