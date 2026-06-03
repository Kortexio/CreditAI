using CreditAI.Infrastructure.Tenancy;

namespace CreditAI.API.Middleware;

/// <summary>
/// Garante que pedidos autenticados com claim tenant_id propagam o header para downstream.
/// </summary>
public sealed class TenantHeaderMiddleware
{
    private readonly RequestDelegate _next;

    public TenantHeaderMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.ContainsKey(HttpTenantContext.TenantHeaderName))
        {
            var claim = context.User.FindFirst(HttpTenantContext.TenantClaimType)?.Value
                ?? context.User.FindFirst("tid")?.Value;
            if (Guid.TryParse(claim, out _))
                context.Request.Headers[HttpTenantContext.TenantHeaderName] = claim;
        }

        await _next(context);
    }
}
