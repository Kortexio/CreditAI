using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace CreditAI.Infrastructure.Tenancy;

public sealed class HttpTenantContext : ITenantContext
{
    public const string TenantHeaderName = "X-Tenant-Id";
    public const string TenantClaimType = "tenant_id";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId => ResolveTenantId();

    public bool IsFilterEnabled => TenantId.HasValue && TenantId.Value != Guid.Empty;

    private Guid? ResolveTenantId()
    {
        var http = _httpContextAccessor.HttpContext;
        if (http is null)
            return null;

        if (http.Request.Headers.TryGetValue(TenantHeaderName, out var headerValues)
            && Guid.TryParse(headerValues.FirstOrDefault(), out var fromHeader))
            return fromHeader;

        var claim = http.User.FindFirst(TenantClaimType)?.Value
            ?? http.User.FindFirst("tid")?.Value;

        return Guid.TryParse(claim, out var fromClaim) ? fromClaim : null;
    }
}
