using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/manual-data")]
[Authorize]
public sealed class ManualDataController : ControllerBase
{
    private readonly IManualDataEntryService _manualData;
    private readonly ICreditDecisionPipeline _pipeline;

    public ManualDataController(IManualDataEntryService manualData, ICreditDecisionPipeline pipeline)
    {
        _manualData = manualData;
        _pipeline = pipeline;
    }

    [HttpGet("pending")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<ManualDataPendingItemDto>>> GetPending(
        [FromQuery] int take = 20,
        CancellationToken ct = default)
    {
        var items = await _manualData.GetPendingAsync(take, ct);
        return Ok(items);
    }

    [HttpGet("{requestId:guid}/form")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<ManualDataEntryFormDto>> GetForm(Guid requestId, CancellationToken ct)
    {
        try
        {
            var form = await _manualData.GetFormAsync(requestId, ct);
            return Ok(form);
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Pedido não encontrado",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost("{requestId:guid}/submit")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<ManualDataSubmitResult>> Submit(
        Guid requestId,
        [FromBody] SubmitManualDataRequest body,
        CancellationToken ct)
    {
        try
        {
            var result = await _manualData.SubmitAsync(
                new SubmitManualDataCommand(
                    requestId,
                    ManualDataEntryPolicy.NormalizeSourceKey(body.SourceKey),
                    body.EnteredBy,
                    body.Justification,
                    body.Values),
                ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Entrada manual inválida",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    [HttpPost("{requestId:guid}/resume-pipeline")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<CreditDecisionSnapshot>> ResumePipeline(Guid requestId, CancellationToken ct)
    {
        try
        {
            var snapshot = await _pipeline.BuildDecisionSnapshotAsync(requestId, ct);
            return Ok(snapshot);
        }
        catch (ManualDataRequiredException ex)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Title = "Dados manuais pendentes",
                Detail = ex.Message,
                Status = StatusCodes.Status422UnprocessableEntity,
                Extensions = { ["pendingSources"] = ex.PendingSources, ["requestId"] = ex.RequestId }
            });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("CRC indispon", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("World-Check indispon", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("bloqueado", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pipeline bloqueado",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pipeline inválido",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }
}

public sealed record SubmitManualDataRequest(
    string SourceKey,
    string EnteredBy,
    string Justification,
    IReadOnlyDictionary<string, string> Values
);
