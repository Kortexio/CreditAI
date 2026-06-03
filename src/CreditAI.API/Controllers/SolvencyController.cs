using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/solvency")]
[Authorize]
public sealed class SolvencyController : ControllerBase
{
    private readonly ISolvencyAssessor _solvencyAssessor;

    public SolvencyController(ISolvencyAssessor solvencyAssessor)
    {
        _solvencyAssessor = solvencyAssessor;
    }

    [HttpGet("{requestId:guid}")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<SolvencyAssessmentDto>> GetByRequestId(Guid requestId, CancellationToken ct)
    {
        var assessment = await _solvencyAssessor.GetByRequestIdAsync(requestId, ct);
        if (assessment is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso não encontrado",
                Detail = "Avaliação de solvabilidade não encontrada para o pedido.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(assessment);
    }
}
