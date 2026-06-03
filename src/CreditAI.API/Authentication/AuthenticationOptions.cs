namespace CreditAI.API.Authentication;

public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    /// <summary>Development (local) or Entra (Microsoft Entra ID).</summary>
    public string Mode { get; set; } = "Development";

    public string? Authority { get; set; }

    public string? Audience { get; set; }

    public bool IsEntraMode =>
        string.Equals(Mode, "Entra", StringComparison.OrdinalIgnoreCase);
}
