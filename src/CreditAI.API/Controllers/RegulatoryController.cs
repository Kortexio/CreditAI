using CreditAI.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/regulatory")]
[Authorize]
public sealed class RegulatoryController : ControllerBase
{
    private readonly ICrcMonthlyReportService _crcReports;
    private readonly ISupervisorExportService _supervisorExport;
    private readonly ICirbeExportService _cirbeExport;

    public RegulatoryController(
        ICrcMonthlyReportService crcReports,
        ISupervisorExportService supervisorExport,
        ICirbeExportService cirbeExport)
    {
        _crcReports = crcReports;
        _supervisorExport = supervisorExport;
        _cirbeExport = cirbeExport;
    }

    [HttpPost("crc/monthly-report")]
    [Authorize(Policy = "CreditWrite")]
    public async Task<ActionResult<CrcMonthlyReportResult>> SubmitCrcMonthlyReport(
        [FromBody] SubmitCrcMonthlyReportRequest request,
        CancellationToken ct)
    {
        try
        {
            var command = new CrcMonthlyReportCommand(
                request.ReportYear,
                request.ReportMonth,
                request.Entries.Select(e => new CrcMonthlyReportEntry(e.RequestId, e.ExposureAmount)).ToList());

            var result = await _crcReports.SubmitAsync(command, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Reporte CRC invalido",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }

    [HttpGet("supervisor-export")]
    [Authorize(Policy = "AuditRead")]
    public async Task<ActionResult<SupervisorExportDto>> GetSupervisorExport(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int maxDecisions = 500,
        CancellationToken ct = default)
    {
        var export = await _supervisorExport.BuildExportAsync(
            new SupervisorExportQuery(from, to, maxDecisions),
            ct);
        return Ok(export);
    }

    [HttpGet("cirbe-export")]
    [Authorize(Policy = "AuditRead")]
    public async Task<ActionResult<CirbeExportDto>> GetCirbeExport(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] Guid? tenantId,
        CancellationToken ct = default)
    {
        var export = await _cirbeExport.BuildExportAsync(
            new CirbeExportQuery(from, to, tenantId),
            ct);
        return Ok(export);
    }
}

public sealed record SubmitCrcMonthlyReportRequest(
    int ReportYear,
    int ReportMonth,
    IReadOnlyList<CrcMonthlyReportEntryRequest> Entries
);

public sealed record CrcMonthlyReportEntryRequest(Guid RequestId, decimal ExposureAmount);
