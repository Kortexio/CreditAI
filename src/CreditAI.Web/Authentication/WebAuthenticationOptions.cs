namespace CreditAI.Web.Authentication;

public sealed class WebAuthenticationOptions
{
    public const string SectionName = "Authentication";

    public string Mode { get; set; } = "Development";

    public string? Authority { get; set; }

    public string? Audience { get; set; }

    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public string CallbackPath { get; set; } = "/signin-oidc";

    public string? ApiScope { get; set; }

    public bool IsEntraMode =>
        string.Equals(Mode, "Entra", StringComparison.OrdinalIgnoreCase);
}
