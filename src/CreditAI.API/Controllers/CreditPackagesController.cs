using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/credit-packages")]
[Authorize]
public sealed class CreditPackagesController : ControllerBase
{
    private readonly ICreditDecisionPackageService _packageService;

    public CreditPackagesController(ICreditDecisionPackageService packageService)
    {
        _packageService = packageService;
    }

    [HttpGet("{requestId:guid}")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<CreditProcessPackageDto>> GetByRequestId(Guid requestId, CancellationToken ct)
    {
        var package = await _packageService.GetProcessPackageAsync(requestId, ct);
        if (package is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso não encontrado",
                Detail = "Pedido não encontrado.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(package);
    }

    [HttpPost("{requestId:guid}/finalize")]
    [Authorize(Policy = "MfaCreditWrite")]
    public async Task<ActionResult<CreditFinalDecisionDto>> Finalize(
        Guid requestId,
        [FromBody] FinalizeCreditDecisionRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _packageService.FinalizeDecisionAsync(
                new FinalizeCreditDecisionCommand(
                    requestId,
                    request.DecidedBy,
                    request.Decision,
                    request.Justification,
                    request.ReviewDurationMs,
                    request.OverrideFlag,
                    request.UseAiRecommendationWhenAligned),
                ct);
            return Ok(result);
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
        catch (InvalidOperationException ex) when (ex.Message.Contains("incompleto", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pacote incompleto",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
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

public sealed record FinalizeCreditDecisionRequest(
    string DecidedBy,
    string Decision,
    string Justification,
    int ReviewDurationMs,
    bool OverrideFlag,
    bool UseAiRecommendationWhenAligned = false
);
