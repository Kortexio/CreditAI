using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/monitoring")]
[Authorize]
public sealed class MonitoringController : ControllerBase
{
    private readonly IEarlyWarningMonitorService _monitoring;
    private readonly IEarlyWarningBatchRunner _batchRunner;

    public MonitoringController(
        IEarlyWarningMonitorService monitoring,
        IEarlyWarningBatchRunner batchRunner)
    {
        _monitoring = monitoring;
        _batchRunner = batchRunner;
    }

    [HttpGet("signals")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<EarlyWarningSignalDto>>> GetSignals([FromQuery] int take = 50, CancellationToken ct = default)
    {
        var items = await _monitoring.GetSignalsAsync(take, ct);
        return Ok(items);
    }

    [HttpGet("watchlist")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<WatchlistEntryDto>>> GetWatchlist([FromQuery] int take = 50, CancellationToken ct = default)
    {
        var items = await _monitoring.GetWatchlistAsync(take, ct);
        return Ok(items);
    }

    [HttpPost("batch-run")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<object>> RunBatch(CancellationToken ct)
    {
        var count = await _batchRunner.RunBatchAsync(ct);
        return Ok(new { processed = count });
    }

    [HttpPost("evaluate/{requestId:guid}")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<EarlyWarningEvaluationResult>> Evaluate(Guid requestId, CancellationToken ct)
    {
        try
        {
            var result = await _monitoring.EvaluatePostConcessionAsync(requestId, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Monitorizacao indisponivel",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }
}
