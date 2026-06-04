using CreditAI.Infrastructure.Authentication;
using CreditAI.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;

namespace CreditAI.Web.Services;

public sealed class ApiAccessTokenHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IConfiguration _configuration;

    public ApiAccessTokenHandler(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
    {
        _httpContextAccessor = httpContextAccessor;
        _configuration = configuration;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var context = _httpContextAccessor.HttpContext;
        if (context is not null)
        {
            var token = await context.GetTokenAsync("access_token");
            if (string.IsNullOrWhiteSpace(token) && context.User.Identity?.IsAuthenticated == true)
            {
                var email = context.User.FindFirstValue(ClaimTypes.Email)
                    ?? context.User.Identity?.Name
                    ?? "unknown";
                var roles = context.User.FindAll(ClaimTypes.Role).Select(c => c.Value);
                var signingKey = _configuration["Authentication:DevelopmentSigningKey"]
                    ?? DevelopmentApiToken.DefaultSigningKey;
                token = DevelopmentApiToken.Create(email, roles, signingKey);
            }

            if (!string.IsNullOrWhiteSpace(token))
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var tenantClaim = context.User.FindFirst(HttpTenantContext.TenantClaimType)?.Value
                ?? context.User.FindFirst("tid")?.Value;
            if (Guid.TryParse(tenantClaim, out _) && !request.Headers.Contains(HttpTenantContext.TenantHeaderName))
                request.Headers.TryAddWithoutValidation(HttpTenantContext.TenantHeaderName, tenantClaim);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
