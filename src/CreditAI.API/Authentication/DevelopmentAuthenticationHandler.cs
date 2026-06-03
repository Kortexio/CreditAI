using System.Security.Claims;
using System.Text.Encodings.Web;
using CreditAI.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace CreditAI.API.Authentication;

public sealed class DevelopmentAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Development";
    public const string DevBearerToken = "dev";

    private readonly IConfiguration _configuration;

    public DevelopmentAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration)
        : base(options, logger, encoder)
    {
        _configuration = configuration;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var token = header["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
            return Task.FromResult(AuthenticateResult.Fail("Bearer token em falta."));

        ClaimsPrincipal principal;
        if (string.Equals(token, DevBearerToken, StringComparison.Ordinal))
        {
            principal = CreateDevPrincipal();
        }
        else
        {
            var signingKey = _configuration["Authentication:DevelopmentSigningKey"]
                ?? DevelopmentApiToken.DefaultSigningKey;
            if (!DevelopmentApiToken.TryValidate(token, signingKey, out var validated) || validated is null)
                return Task.FromResult(AuthenticateResult.Fail("Token de desenvolvimento inválido ou expirado."));

            principal = validated;
        }

        if (Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeader)
            && Guid.TryParse(tenantHeader.FirstOrDefault(), out var tenantId)
            && principal.Identity is ClaimsIdentity identity)
        {
            identity.AddClaim(new Claim("tenant_id", tenantId.ToString()));
        }

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }

    private static ClaimsPrincipal CreateDevPrincipal()
    {
        var identity = new ClaimsIdentity(SchemeName);
        identity.AddClaim(new Claim(ClaimTypes.Name, "dev-analyst@creditai.local"));
        identity.AddClaim(new Claim("preferred_username", "dev-analyst@creditai.local"));
        identity.AddClaim(new Claim(ClaimTypes.Role, "Analyst"));
        identity.AddClaim(new Claim(ClaimTypes.Role, "Supervisor"));
        identity.AddClaim(new Claim(ClaimTypes.Role, "Auditor"));
        identity.AddClaim(new Claim(ClaimTypes.Role, "RiskValidator"));
        identity.AddClaim(new Claim(ClaimTypes.Role, "AmlOfficer"));
        identity.AddClaim(new Claim("roles", "Analyst"));
        identity.AddClaim(new Claim("roles", "Supervisor"));
        identity.AddClaim(new Claim("roles", "Auditor"));
        identity.AddClaim(new Claim("roles", "RiskValidator"));
        identity.AddClaim(new Claim("roles", "AmlOfficer"));
        return new ClaimsPrincipal(identity);
    }
}
