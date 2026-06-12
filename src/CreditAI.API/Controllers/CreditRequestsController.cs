using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/credit-requests")]
[Authorize]
public sealed class CreditRequestsController : ControllerBase
{
    private readonly ICreditRequestIntakeService _intakeService;

    public CreditRequestsController(ICreditRequestIntakeService intakeService)
    {
        _intakeService = intakeService;
    }

    [HttpPost]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<CreditRequestDto>> Create([FromBody] CreateCreditRequestRequest request, CancellationToken ct)
    {
        if (request.AmountRequested <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pedido inválido",
                Detail = "AmountRequested deve ser maior que zero.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request.TermMonths <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pedido inválido",
                Detail = "TermMonths deve ser maior que zero.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (string.IsNullOrWhiteSpace(request.Purpose))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Pedido inválido",
                Detail = "Purpose é obrigatório.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (!request.Consents.CreditAssessment || !request.Consents.RegulatoryCompliance)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Consentimentos obrigatórios",
                Detail = "CreditAssessment e RegulatoryCompliance devem ser aceites (RGPD Art. 6).",
                Status = StatusCodes.Status400BadRequest
            });
        }

        try
        {
            var command = new CreateCreditRequestCommand(
                request.TenantId,
                request.ApplicantType,
                request.Segment,
                request.AmountRequested,
                request.TermMonths,
                request.Purpose,
                request.Consents,
                request.SubjectTaxId,
                request.ApplicantMarket);

            var created = await _intakeService.CreateAsync(command, ct);
            return CreatedAtAction(nameof(GetById), new { requestId = created.Id }, created);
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

    [HttpGet("{requestId:guid}")]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<CreditRequestDto>> GetById(Guid requestId, CancellationToken ct)
    {
        var request = await _intakeService.GetByIdAsync(requestId, ct);
        if (request is null)
            return NotFound();

        return Ok(request);
    }

    [HttpGet]
    [Authorize(Policy = "CreditRead")]
    public async Task<ActionResult<IReadOnlyList<CreditRequestDto>>> GetLatest([FromQuery] int take = 20, CancellationToken ct = default)
    {
        var latest = await _intakeService.GetLatestAsync(take, ct);
        return Ok(latest);
    }
}

public sealed record CreateCreditRequestRequest(
    Guid TenantId,
    ApplicantType ApplicantType,
    ApplicantSegment Segment,
    decimal AmountRequested,
    int TermMonths,
    string Purpose,
    CreditRequestConsents Consents,
    string? SubjectTaxId = null,
    ApplicantMarket? ApplicantMarket = null
);
