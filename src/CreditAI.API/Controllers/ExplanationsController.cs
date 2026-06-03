using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/explanations")]
[Authorize]
public sealed class ExplanationsController : ControllerBase
{
    private readonly IApplicantExplanationService _explanations;

    public ExplanationsController(IApplicantExplanationService explanations)
    {
        _explanations = explanations;
    }

    [HttpGet("by-request/{requestId:guid}")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<ApplicantExplanationDto>> GetByRequestId(Guid requestId, CancellationToken ct)
    {
        var explanation = await _explanations.GetByRequestIdAsync(requestId, ct);
        if (explanation is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso nao encontrado",
                Detail = "Explicacao ao titular ainda nao disponivel para este pedido.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(explanation);
    }
}
