using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/models")]
[Authorize]
public sealed class ModelsController : ControllerBase
{
    private readonly IModelRegistryService _modelRegistry;
    private readonly IModelDriftMonitor _modelDriftMonitor;
    private readonly IModelBacktestingService _modelBacktesting;

    public ModelsController(
        IModelRegistryService modelRegistry,
        IModelDriftMonitor modelDriftMonitor,
        IModelBacktestingService modelBacktesting)
    {
        _modelRegistry = modelRegistry;
        _modelDriftMonitor = modelDriftMonitor;
        _modelBacktesting = modelBacktesting;
    }

    [HttpGet("drift-alerts")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<ModelDriftAlertDto>>> ListDriftAlerts(
        [FromQuery] ApplicantSegment? segment,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        var alerts = await _modelDriftMonitor.GetAlertsAsync(segment, take, ct);
        return Ok(alerts);
    }

    [HttpGet("backtests")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<ModelBacktestReportDto>>> ListBacktests(
        [FromQuery] Guid? modelId,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        var reports = await _modelBacktesting.GetReportsAsync(modelId, take, ct);
        return Ok(reports);
    }

    [HttpGet]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<ModelRegistryEntryDto>>> List([FromQuery] ApplicantSegment? segment, CancellationToken ct)
    {
        var items = await _modelRegistry.GetEntriesAsync(segment, ct);
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Policy = "ModelRiskWrite")]
    public async Task<ActionResult<ModelRegistryEntryDto>> RegisterDraft([FromBody] RegisterModelDraftRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _modelRegistry.RegisterDraftAsync(
                new RegisterModelDraftCommand(
                    request.Segment,
                    request.ModelVersion,
                    request.ValidationSummary,
                    request.CreatedBy,
                    request.ModelCardUri,
                    request.Metrics,
                    request.FairnessPassed,
                    request.IndependentValidatedBy),
                ct);
            return Ok(created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pedido invalido",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    [HttpPost("{modelId:guid}/backtest")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<ModelBacktestReportDto>> RunBacktest(
        Guid modelId,
        [FromBody] RunModelBacktestRequest request,
        CancellationToken ct)
    {
        try
        {
            var report = await _modelBacktesting.RunBacktestAsync(
                new RunModelBacktestCommand(modelId, request.RunBy),
                ct);
            return Ok(report);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("nao encontrado", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso nao encontrado",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost("approve")]
    [Authorize(Policy = "ModelRiskWrite")]
    public async Task<ActionResult<ModelRegistryEntryDto>> Approve([FromBody] ApproveModelRequest request, CancellationToken ct)
    {
        try
        {
            var approved = await _modelRegistry.ApproveAsync(
                new ApproveModelCommand(request.ModelId, request.ApprovedBy, request.ApprovalNotes),
                ct);
            return Ok(approved);
        }
        catch (InvalidOperationException ex) when (IsModelNotFound(ex))
        {
            return NotFound(new ProblemDetails
            {
                Title = "Recurso nao encontrado",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Gate MRM", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Gate MRM nao satisfeito",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pedido invalido",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    private static bool IsModelNotFound(InvalidOperationException ex) =>
        ex.Message.Contains("encontrado", StringComparison.OrdinalIgnoreCase)
        && ex.Message.Contains("modelo", StringComparison.OrdinalIgnoreCase);
}

public sealed record RegisterModelDraftRequest(
    ApplicantSegment Segment,
    string ModelVersion,
    string ValidationSummary,
    string CreatedBy,
    string ModelCardUri,
    ModelMetricsDto Metrics,
    bool FairnessPassed,
    string IndependentValidatedBy
);

public sealed record RunModelBacktestRequest(string RunBy);

public sealed record ApproveModelRequest(
    Guid ModelId,
    string ApprovedBy,
    string ApprovalNotes
);
