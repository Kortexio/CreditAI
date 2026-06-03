using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/human-review")]
[Authorize]
public sealed class HumanReviewController : ControllerBase
{
    private readonly IHumanReviewService _humanReviewService;

    public HumanReviewController(IHumanReviewService humanReviewService)
    {
        _humanReviewService = humanReviewService;
    }

    [HttpGet("queue")]
    [Authorize(Policy = "HumanReviewRead")]
    public async Task<ActionResult<IReadOnlyList<HumanReviewQueueItemDto>>> GetQueue(CancellationToken ct)
    {
        var queue = await _humanReviewService.GetQueueAsync(ct);
        return Ok(queue);
    }

    [HttpPost("queue")]
    [Authorize(Policy = "HumanReviewWrite")]
    public async Task<ActionResult<HumanReviewQueueItemDto>> Enqueue(
        [FromBody] EnqueueHumanReviewRequestCommand command,
        CancellationToken ct)
    {
        try
        {
            var item = await _humanReviewService.EnqueueRequestAsync(command, ct);
            return Ok(item);
        }
        catch (InvalidOperationException ex) when (IsConcurrencyConflict(ex))
        {
            return BuildProblem(StatusCodes.Status409Conflict, "Conflito concorrente", ex.Message);
        }
        catch (InvalidOperationException ex) when (IsNotFound(ex))
        {
            return BuildProblem(StatusCodes.Status404NotFound, "Recurso não encontrado", ex.Message);
        }
    }

    [HttpGet("history")]
    [Authorize(Policy = "HumanReviewRead")]
    public async Task<ActionResult<IReadOnlyList<HumanReviewDecisionHistoryDto>>> GetHistory(
        [FromQuery] int take = 20,
        CancellationToken ct = default)
    {
        var history = await _humanReviewService.GetDecisionHistoryAsync(take, ct);
        return Ok(history);
    }

    [HttpPost("decisions")]
    [Authorize(Policy = "HumanReviewWrite")]
    public async Task<ActionResult<HumanReviewDecisionDto>> RegisterDecision(
        [FromBody] RegisterHumanReviewDecisionCommand command,
        CancellationToken ct)
    {
        try
        {
            var decision = await _humanReviewService.RegisterDecisionAsync(command, ct);
            return Ok(decision);
        }
        catch (InvalidOperationException ex) when (IsConcurrencyConflict(ex))
        {
            return BuildProblem(StatusCodes.Status409Conflict, "Conflito concorrente", ex.Message);
        }
        catch (InvalidOperationException ex) when (IsNotFound(ex))
        {
            return BuildProblem(StatusCodes.Status404NotFound, "Recurso não encontrado", ex.Message);
        }
    }

    [HttpPost("decisions/batch")]
    [Authorize(Policy = "HumanReviewWrite")]
    public async Task<ActionResult<IReadOnlyList<HumanReviewDecisionDto>>> RegisterBatchDecision(
        [FromBody] RegisterBatchHumanReviewDecisionCommand command,
        CancellationToken ct)
    {
        try
        {
            var decisions = await _humanReviewService.RegisterBatchDecisionsAsync(command, ct);
            return Ok(decisions);
        }
        catch (InvalidOperationException ex) when (IsConcurrencyConflict(ex))
        {
            return BuildProblem(StatusCodes.Status409Conflict, "Conflito concorrente", ex.Message);
        }
        catch (InvalidOperationException ex) when (IsNotFound(ex))
        {
            return BuildProblem(StatusCodes.Status404NotFound, "Recurso não encontrado", ex.Message);
        }
        catch (InvalidOperationException ex) when (IsDomainValidation(ex))
        {
            return BuildProblem(StatusCodes.Status400BadRequest, "Pedido inválido", ex.Message);
        }
    }

    private static bool IsConcurrencyConflict(InvalidOperationException ex) =>
        ex.Message.Contains("Conflito concorrente", StringComparison.OrdinalIgnoreCase);

    private static bool IsNotFound(InvalidOperationException ex) =>
        ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase);

    private static bool IsDomainValidation(InvalidOperationException ex) =>
        ex.Message.Contains("não existem na fila", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("sem decisões recuperáveis", StringComparison.OrdinalIgnoreCase);

    private ActionResult BuildProblem(int statusCode, string title, string detail) =>
        StatusCode(statusCode, new ProblemDetails
        {
            Title = title,
            Detail = detail,
            Status = statusCode
        });
}
