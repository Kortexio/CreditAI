using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace CreditAI.Web.Authentication;

public static class WebAuthenticationExtensions
{
    public static IServiceCollection AddCreditAiWebAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authOptions = configuration.GetSection(WebAuthenticationOptions.SectionName).Get<WebAuthenticationOptions>()
            ?? new WebAuthenticationOptions();

        services.Configure<WebAuthenticationOptions>(configuration.GetSection(WebAuthenticationOptions.SectionName));

        var authenticationBuilder = services.AddAuthentication(options =>
        {
            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = authOptions.IsEntraMode
                ? OpenIdConnectDefaults.AuthenticationScheme
                : CookieAuthenticationDefaults.AuthenticationScheme;
        }).AddCookie();

        if (authOptions.IsEntraMode)
        {
            if (string.IsNullOrWhiteSpace(authOptions.Authority)
                || string.IsNullOrWhiteSpace(authOptions.ClientId)
                || string.IsNullOrWhiteSpace(authOptions.ClientSecret))
            {
                throw new InvalidOperationException(
                    "Authentication:Authority, ClientId e ClientSecret são obrigatórios quando Mode=Entra.");
            }

            authenticationBuilder.AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
            {
                options.Authority = authOptions.Authority;
                options.ClientId = authOptions.ClientId;
                options.ClientSecret = authOptions.ClientSecret;
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.SaveTokens = true;
                options.GetClaimsFromUserInfoEndpoint = true;
                options.CallbackPath = authOptions.CallbackPath;
                options.MapInboundClaims = false;

                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                options.Scope.Add("email");
                if (!string.IsNullOrWhiteSpace(authOptions.ApiScope))
                    options.Scope.Add(authOptions.ApiScope);

                options.TokenValidationParameters.NameClaimType = "preferred_username";
                options.TokenValidationParameters.RoleClaimType = "roles";

                options.Events = new OpenIdConnectEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (context.Principal?.Identity is ClaimsIdentity identity)
                            NormalizeRoleClaims(identity);
                        return Task.CompletedTask;
                    }
                };
            });
        }

        services.AddAuthorization(options =>
        {
            options.AddPolicy("CreditRead", policy => policy.RequireRole(
                "Analyst", "Supervisor", "Auditor", "RiskValidator", "AmlOfficer"));
            options.AddPolicy("CreditWrite", policy => policy.RequireRole("Analyst", "Supervisor"));
            options.AddPolicy("ModelRiskWrite", policy => policy.RequireRole("RiskValidator", "Supervisor"));
            options.AddPolicy("AmlOfficerWrite", policy => policy.RequireRole("AmlOfficer", "Supervisor"));
            options.AddPolicy("HumanReviewRead", policy => policy.RequireRole("Analyst", "Supervisor", "Auditor"));
            options.AddPolicy("HumanReviewWrite", policy => policy.RequireRole("Analyst", "Supervisor"));
            options.AddPolicy("AuditRead", policy => policy.RequireRole("Auditor", "Supervisor"));
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }

    public static WebApplication MapCreditAiAccountEndpoints(this WebApplication app)
    {
        var authOptions = app.Configuration.GetSection(WebAuthenticationOptions.SectionName).Get<WebAuthenticationOptions>()
            ?? new WebAuthenticationOptions();

        if (authOptions.IsEntraMode)
        {
            app.MapGet("/account/login", async (HttpContext context, string? returnUrl) =>
            {
                var target = string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl;
                await context.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme, new AuthenticationProperties
                {
                    RedirectUri = target
                });
            }).AllowAnonymous();

            app.MapGet("/account/logout", async (HttpContext context) =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                await context.SignOutAsync(OpenIdConnectDefaults.AuthenticationScheme, new AuthenticationProperties
                {
                    RedirectUri = "/"
                });
            }).RequireAuthorization();
        }
        else
        {
            app.MapGet("/account/login", () => Results.Redirect("/account/dev-login")).AllowAnonymous();
            app.MapGet("/account/dev-login", async (HttpContext context, string? returnUrl) =>
            {
                var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
                identity.AddClaim(new Claim(ClaimTypes.Name, "dev-analyst@creditai.local"));
                identity.AddClaim(new Claim("preferred_username", "dev-analyst@creditai.local"));
                identity.AddClaim(new Claim("roles", "Analyst"));
                identity.AddClaim(new Claim("roles", "Supervisor"));
                identity.AddClaim(new Claim("roles", "Auditor"));
                identity.AddClaim(new Claim("roles", "RiskValidator"));
                identity.AddClaim(new Claim("roles", "AmlOfficer"));

                var principal = new ClaimsPrincipal(identity);
                var properties = new AuthenticationProperties
                {
                    RedirectUri = string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl
                };
                properties.StoreTokens(
                [
                    new AuthenticationToken { Name = "access_token", Value = "dev" }
                ]);

                await context.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal,
                    properties);

                context.Response.Redirect(properties.RedirectUri);
            }).AllowAnonymous();

            app.MapGet("/account/logout", async (HttpContext context) =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                context.Response.Redirect("/");
            }).AllowAnonymous();
        }

        return app;
    }

    private static void NormalizeRoleClaims(ClaimsIdentity identity)
    {
        var roleTypes = new[]
        {
            "roles",
            ClaimTypes.Role,
            "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
        };

        var existing = identity.FindAll("roles").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var roleType in roleTypes)
        {
            foreach (var claim in identity.FindAll(roleType))
            {
                if (existing.Add(claim.Value))
                    identity.AddClaim(new Claim("roles", claim.Value));
            }
        }
    }
}
