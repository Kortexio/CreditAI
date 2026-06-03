using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/aml")]
[Authorize]
public sealed class AmlController : ControllerBase
{
    private readonly IAmlScreeningService _amlScreening;
    private readonly IUifGoAmlExportService _goAmlExport;

    public AmlController(IAmlScreeningService amlScreening, IUifGoAmlExportService goAmlExport)
    {
        _amlScreening = amlScreening;
        _goAmlExport = goAmlExport;
    }

    [HttpGet("cases")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<AmlCaseDto>>> ListCases([FromQuery] int take = 50, CancellationToken ct = default)
    {
        var items = await _amlScreening.GetCasesAsync(take, ct);
        return Ok(items);
    }

    [HttpGet("cases/by-request/{requestId:guid}")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<AmlCaseDto>> GetByRequestId(Guid requestId, CancellationToken ct)
    {
        var item = await _amlScreening.GetCaseByRequestIdAsync(requestId, ct);
        if (item is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso não encontrado",
                Detail = "Caso AML não encontrado para o pedido.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(item);
    }

    [HttpGet("cases/{caseId:guid}/goaml-export")]
    [Authorize(Policy = "AmlOfficerWrite")]
    public async Task<IActionResult> ExportGoAml(Guid caseId, CancellationToken ct)
    {
        try
        {
            var export = await _goAmlExport.ExportCaseAsync(caseId, ct);
            return File(export.Content, export.ContentType, export.FileName);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("nao encontrado", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso não encontrado",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pedido inválido",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    [HttpPost("cases/{caseId:guid}/uif-report")]
    [Authorize(Policy = "AmlOfficerWrite")]
    public async Task<ActionResult<AmlCaseDto>> ReportToUif(Guid caseId, [FromBody] ReportAmlToUifRequest request, CancellationToken ct)
    {
        try
        {
            var reported = await _amlScreening.ReportToUifAsync(
                new ReportAmlToUifCommand(caseId, request.ReportedBy),
                ct);
            return Ok(reported);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso não encontrado",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pedido inválido",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }
}

public sealed record ReportAmlToUifRequest(string ReportedBy);
