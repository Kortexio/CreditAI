using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

/// <summary>
/// API de integração B2B (sem dependência FinSight). Consumida por adaptadores externos.
/// </summary>
[ApiController]
[Route("api/integration")]
[Authorize(Policy = "CreditRead")]
public sealed class IntegrationController : ControllerBase
{
    private readonly ICreditRequestIntakeService _intake;
    private readonly ICreditDecisionPipeline _pipeline;

    public IntegrationController(
        ICreditRequestIntakeService intake,
        ICreditDecisionPipeline pipeline)
    {
        _intake = intake;
        _pipeline = pipeline;
    }

    [HttpGet("entities/{entityId}/credit-score")]
    public async Task<ActionResult<EntityCreditScoreResponse>> GetCreditScoreByEntity(
        string entityId,
        CancellationToken ct)
    {
        var request = await _intake.GetLatestBySubjectTaxIdAsync(entityId, ct);
        if (request is null)
            return NotFound();

        try
        {
            var snapshot = await _pipeline.BuildDecisionSnapshotAsync(request.Id, ct);
            return Ok(new EntityCreditScoreResponse(
                EntityId: entityId,
                RequestId: request.Id,
                Score: snapshot.ScorePoints,
                RiskClass: snapshot.RiskClass,
                ProbabilityOfDefault: (decimal)snapshot.Pd12m,
                ScoredAt: request.CreatedAt));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("não encontrad", StringComparison.OrdinalIgnoreCase)
            || ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound();
        }
    }

    public sealed record EntityCreditScoreResponse(
        string EntityId,
        Guid RequestId,
        int Score,
        string RiskClass,
        decimal ProbabilityOfDefault,
        DateTimeOffset? ScoredAt);
}
