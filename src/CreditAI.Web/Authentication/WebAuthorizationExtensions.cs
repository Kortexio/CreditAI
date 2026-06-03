using CreditAI.Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace CreditAI.Web.Authentication;

public static class WebAuthorizationExtensions
{
    public static IServiceCollection AddCreditAiWebAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy("CreditRead", policy => policy.RequireRole(
                CreditAiRoles.Analyst, CreditAiRoles.Supervisor, CreditAiRoles.Auditor,
                CreditAiRoles.RiskValidator, CreditAiRoles.AmlOfficer));
            options.AddPolicy("CreditWrite", policy => policy.RequireRole(
                CreditAiRoles.Analyst, CreditAiRoles.Supervisor));
            options.AddPolicy("ModelRiskWrite", policy => policy.RequireRole(
                CreditAiRoles.RiskValidator, CreditAiRoles.Supervisor));
            options.AddPolicy("AmlOfficerWrite", policy => policy.RequireRole(
                CreditAiRoles.AmlOfficer, CreditAiRoles.Supervisor));
            options.AddPolicy("HumanReviewRead", policy => policy.RequireRole(
                CreditAiRoles.Analyst, CreditAiRoles.Supervisor, CreditAiRoles.Auditor));
            options.AddPolicy("HumanReviewWrite", policy => policy.RequireRole(
                CreditAiRoles.Analyst, CreditAiRoles.Supervisor));
            options.AddPolicy("AuditRead", policy => policy.RequireRole(
                CreditAiRoles.Auditor, CreditAiRoles.Supervisor));
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }
}
