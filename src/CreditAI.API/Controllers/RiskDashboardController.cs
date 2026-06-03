using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/risk-dashboard")]
[Authorize(Policy = "CreditRead")]
public sealed class RiskDashboardController : ControllerBase
{
    private readonly IRiskDashboardService _dashboard;

    public RiskDashboardController(IRiskDashboardService dashboard)
    {
        _dashboard = dashboard;
    }

    [HttpGet("kpis")]
    public async Task<ActionResult<RiskDashboardKpisDto>> GetKpis(
        [FromQuery] Guid? tenantId,
        CancellationToken ct)
    {
        if (!tenantId.HasValue
            && Request.Headers.TryGetValue(HttpTenantContext.TenantHeaderName, out var header)
            && Guid.TryParse(header.FirstOrDefault(), out var fromHeader))
        {
            tenantId = fromHeader;
        }

        var kpis = await _dashboard.GetKpisAsync(tenantId, ct);
        return Ok(kpis);
    }
}
