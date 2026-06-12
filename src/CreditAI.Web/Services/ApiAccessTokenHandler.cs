using CreditAI.Infrastructure.Authentication;
using CreditAI.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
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
        var user = context?.User ?? new ClaimsPrincipal();

        if (user.Identity?.IsAuthenticated != true && context?.RequestServices.GetService<AuthenticationStateProvider>() is AuthenticationStateProvider authStateProvider)
        {
            var authState = await authStateProvider.GetAuthenticationStateAsync();
            user = authState.User;
        }

        var token = context is not null ? await context.GetTokenAsync("access_token") : null;
        if (string.IsNullOrWhiteSpace(token) && user.Identity?.IsAuthenticated == true)
        {
            var email = user.FindFirstValue(ClaimTypes.Email)
                ?? user.FindFirstValue("preferred_username")
                ?? user.Identity?.Name
                ?? "unknown";
            var roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value);
            var signingKey = _configuration["Authentication:DevelopmentSigningKey"]
                ?? DevelopmentApiToken.DefaultSigningKey;
            token = DevelopmentApiToken.Create(email, roles, signingKey);
        }

        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var tenantClaim = user.FindFirst(HttpTenantContext.TenantClaimType)?.Value
            ?? user.FindFirst("tid")?.Value;
        if (Guid.TryParse(tenantClaim, out _) && !request.Headers.Contains(HttpTenantContext.TenantHeaderName))
            request.Headers.TryAddWithoutValidation(HttpTenantContext.TenantHeaderName, tenantClaim);

        return await base.SendAsync(request, cancellationToken);
    }
}
