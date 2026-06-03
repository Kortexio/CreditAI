using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/ops")]
public sealed class OpsController : ControllerBase
{
    private readonly IOperationalHealthService _health;

    public OpsController(IOperationalHealthService health)
    {
        _health = health;
    }

    [HttpGet("providers-health")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<OperationalHealthReportDto>> GetProvidersHealth(CancellationToken ct)
    {
        var report = await _health.GetReportAsync(ct);
        return Ok(report);
    }
}
