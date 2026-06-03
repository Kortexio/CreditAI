using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/credit-decisions")]
[Authorize(Policy = "CreditRead")]
public sealed class CreditDecisionController : ControllerBase
{
    private readonly ICreditDecisionPipeline _pipeline;

    public CreditDecisionController(ICreditDecisionPipeline pipeline)
    {
        _pipeline = pipeline;
    }

    [HttpGet("{requestId:guid}")]
    public async Task<ActionResult<CreditDecisionSnapshot>> GetByRequestId(Guid requestId, CancellationToken ct)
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
                Title = "Dados manuais obrigatórios",
                Detail = ex.Message,
                Status = StatusCodes.Status422UnprocessableEntity,
                Extensions = { ["pendingSources"] = ex.PendingSources, ["requestId"] = ex.RequestId }
            });
        }
        catch (InvalidOperationException ex) when (IsNotFound(ex))
        {
            return StatusCode(StatusCodes.Status404NotFound, new ProblemDetails
            {
                Title = "Recurso não encontrado",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (InvalidOperationException ex) when (IsCrcUnavailable(ex))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "Fonte regulatória indisponível",
                Detail = ex.Message,
                Status = StatusCodes.Status503ServiceUnavailable
            });
        }
        catch (InvalidOperationException ex) when (IsAmlSanctionsBlock(ex))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Title = "Bloqueio AML",
                Detail = ex.Message,
                Status = StatusCodes.Status403Forbidden
            });
        }
    }

    private static bool IsNotFound(InvalidOperationException ex) =>
        ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase);

    private static bool IsCrcUnavailable(InvalidOperationException ex) =>
        ex.Message.Contains("CRC indispon", StringComparison.OrdinalIgnoreCase);

    private static bool IsAmlSanctionsBlock(InvalidOperationException ex) =>
        ex.Message.Contains("bloqueado", StringComparison.OrdinalIgnoreCase)
        && (ex.Message.Contains("AML", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("sancoes", StringComparison.OrdinalIgnoreCase));
}
