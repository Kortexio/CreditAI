using CreditAI.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authentication;

namespace CreditAI.Web.Services;

public sealed class ApiAccessTokenHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ApiAccessTokenHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var context = _httpContextAccessor.HttpContext;
        if (context is not null)
        {
            var token = await context.GetTokenAsync("access_token");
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
