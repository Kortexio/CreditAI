using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CreditAI.API.Controllers;

[ApiController]
[Route("api/audit-log")]
[Authorize(Policy = "AuditRead")]
public sealed class AuditLogController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly CreditAiDbContext _dbContext;

    public AuditLogController(IAuditLogService auditLogService, CreditAiDbContext dbContext)
    {
        _auditLogService = auditLogService;
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<AuditLogSearchResultDto>> Search(
        [FromQuery] string? eventType,
        [FromQuery] Guid? entityId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        var result = await _auditLogService.SearchAsync(eventType, entityId, from, to, skip, take, ct);
        return Ok(result);
    }

    [HttpGet("export/json")]
    public async Task<IActionResult> ExportJson(
        [FromQuery] string? eventType,
        [FromQuery] Guid? entityId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int take = 1000,
        CancellationToken ct = default)
    {
        var result = await _auditLogService.SearchAsync(eventType, entityId, from, to, 0, take, ct);
        var json = JsonSerializer.Serialize(result.Items, new JsonSerializerOptions { WriteIndented = true });
        var bytes = Encoding.UTF8.GetBytes(json);
        var sha256 = ComputeSha256(bytes);
        Response.Headers["X-Export-SHA256"] = sha256;

        await AppendExportAuditAsync(
            "AUDIT_LOG_EXPORT_JSON",
            eventType,
            entityId,
            from,
            to,
            result.Items.Count,
            sha256,
            ct);

        return File(bytes, "application/json", $"audit-log-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.json");
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] string? eventType,
        [FromQuery] Guid? entityId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int take = 1000,
        CancellationToken ct = default)
    {
        var result = await _auditLogService.SearchAsync(eventType, entityId, from, to, 0, take, ct);
        var sb = new StringBuilder();
        sb.AppendLine("Id,EventAt,EventType,EntityType,EntityId,PrevHash,RowHash");
        foreach (var item in result.Items)
        {
            sb.AppendLine(string.Join(",",
                item.Id,
                item.EventAt.ToString("O"),
                EscapeCsv(item.EventType),
                EscapeCsv(item.EntityType),
                item.EntityId,
                EscapeCsv(item.PrevHash ?? string.Empty),
                EscapeCsv(item.RowHash)));
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var sha256 = ComputeSha256(bytes);
        Response.Headers["X-Export-SHA256"] = sha256;

        await AppendExportAuditAsync(
            "AUDIT_LOG_EXPORT_CSV",
            eventType,
            entityId,
            from,
            to,
            result.Items.Count,
            sha256,
            ct);

        return File(bytes, "text/csv", $"audit-log-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    private async Task AppendExportAuditAsync(
        string eventType,
        string? filterEventType,
        Guid? filterEntityId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int itemCount,
        string exportSha256,
        CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            filterEventType,
            filterEntityId,
            from,
            to,
            itemCount,
            exportSha256
        });

        var prevHash = await _dbContext.AuditLogs
            .OrderByDescending(x => x.Id)
            .Select(x => x.RowHash)
            .FirstOrDefaultAsync(ct);

        var rowHash = ComputeHash($"{prevHash}|{payload}|{eventType}|{DateTimeOffset.UtcNow:O}");

        _dbContext.AuditLogs.Add(new AuditLogEntity
        {
            EventAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            EntityType = "AuditLogExport",
            EntityId = filterEntityId ?? Guid.Empty,
            PayloadJson = payload,
            PrevHash = prevHash,
            RowHash = rowHash
        });

        await _dbContext.SaveChangesAsync(ct);
    }

    private static string ComputeSha256(byte[] bytes)
    {
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string ComputeHash(string content)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
