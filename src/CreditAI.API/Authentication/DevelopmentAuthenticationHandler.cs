using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace CreditAI.API.Authentication;

public sealed class DevelopmentAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Development";
    public const string DevBearerToken = "dev";

    public DevelopmentAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var token = header["Bearer ".Length..].Trim();
        if (!string.Equals(token, DevBearerToken, StringComparison.Ordinal))
            return Task.FromResult(AuthenticateResult.Fail("Invalid development bearer token."));

        var identity = new ClaimsIdentity(SchemeName);
        identity.AddClaim(new Claim(ClaimTypes.Name, "dev-analyst@creditai.local"));
        identity.AddClaim(new Claim("preferred_username", "dev-analyst@creditai.local"));
        identity.AddClaim(new Claim("roles", "Analyst"));
        identity.AddClaim(new Claim("roles", "Supervisor"));
        identity.AddClaim(new Claim("roles", "Auditor"));
        identity.AddClaim(new Claim("roles", "RiskValidator"));
        identity.AddClaim(new Claim("roles", "AmlOfficer"));

        if (Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeader)
            && Guid.TryParse(tenantHeader.FirstOrDefault(), out var tenantId))
        {
            identity.AddClaim(new Claim("tenant_id", tenantId.ToString()));
        }

        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
