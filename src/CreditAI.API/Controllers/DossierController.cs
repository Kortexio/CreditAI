using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/dossier")]
[Authorize(Policy = "CreditRead")]
public sealed class DossierController : ControllerBase
{
    private readonly ICreditDossierService _dossier;

    public DossierController(ICreditDossierService dossier) => _dossier = dossier;

    [HttpGet("{requestId:guid}")]
    public async Task<ActionResult<CreditDossierDto>> Get(Guid requestId, CancellationToken ct)
    {
        var dossier = await _dossier.GetDossierAsync(requestId, ct);
        if (dossier is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso não encontrado",
                Detail = "Pedido não encontrado.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(dossier);
    }
}
