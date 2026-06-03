using CreditAI.Application.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace CreditAI.API.Authentication;

public static class AuthenticationServiceExtensions
{
    public static IServiceCollection AddCreditAiApiAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authOptions = configuration.GetSection(AuthenticationOptions.SectionName).Get<AuthenticationOptions>()
            ?? new AuthenticationOptions();

        services.Configure<AuthenticationOptions>(configuration.GetSection(AuthenticationOptions.SectionName));

        if (authOptions.IsEntraMode)
        {
            if (string.IsNullOrWhiteSpace(authOptions.Authority) || string.IsNullOrWhiteSpace(authOptions.Audience))
            {
                throw new InvalidOperationException(
                    "Authentication:Authority e Authentication:Audience são obrigatórios quando Mode=Entra.");
            }

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = authOptions.Authority;
                    options.Audience = authOptions.Audience;
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateAudience = true,
                        ValidateIssuer = true,
                        RoleClaimType = "roles",
                        NameClaimType = "preferred_username"
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = EntraRoleClaimsTransformer.NormalizeRolesAsync
                    };
                });
        }
        else
        {
            services.AddAuthentication(DevelopmentAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                    DevelopmentAuthenticationHandler.SchemeName,
                    _ => { });
        }

        services.AddSingleton<IAuthorizationHandler, MfaAuthorizationHandler>();
        services.AddAuthorization(options => ConfigurePolicies(options));
        return services;
    }

    private static void ConfigurePolicies(AuthorizationOptions options)
    {
        options.AddPolicy("CreditRead", policy => policy.RequireRole(
            CreditAiRoles.Analyst, CreditAiRoles.Supervisor, CreditAiRoles.Auditor,
            CreditAiRoles.RiskValidator, CreditAiRoles.AmlOfficer));

        options.AddPolicy("CreditWrite", policy => policy.RequireRole(CreditAiRoles.Analyst, CreditAiRoles.Supervisor));

        options.AddPolicy("MfaCreditWrite", policy =>
        {
            policy.RequireRole(CreditAiRoles.Analyst, CreditAiRoles.Supervisor);
            policy.Requirements.Add(new MfaRequirement());
        });

        options.AddPolicy("ModelRiskWrite", policy => policy.RequireRole(
            CreditAiRoles.RiskValidator, CreditAiRoles.Supervisor));

        options.AddPolicy("AmlOfficerWrite", policy => policy.RequireRole(
            CreditAiRoles.AmlOfficer, CreditAiRoles.Supervisor));

        options.AddPolicy("HumanReviewWrite", policy => policy.RequireRole(CreditAiRoles.Analyst, CreditAiRoles.Supervisor));
        options.AddPolicy("HumanReviewRead", policy => policy.RequireRole(
            CreditAiRoles.Analyst, CreditAiRoles.Supervisor, CreditAiRoles.Auditor));
        options.AddPolicy("AuditRead", policy => policy.RequireRole(CreditAiRoles.Auditor, CreditAiRoles.Supervisor));
    }
}
