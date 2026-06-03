using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Audit;

public sealed class AuditLogService : IAuditLogService
{
    private readonly CreditAiDbContext _dbContext;

    public AuditLogService(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AuditLogSearchResultDto> SearchAsync(
        string? eventType,
        Guid? entityId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int skip,
        int take,
        CancellationToken ct)
    {
        var limit = Math.Clamp(take, 1, 200);
        var safeSkip = Math.Max(0, skip);
        var query = _dbContext.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(x => x.EventType == eventType);

        if (entityId.HasValue)
            query = query.Where(x => x.EntityId == entityId.Value);

        if (from.HasValue)
            query = query.Where(x => x.EventAt >= from.Value);

        if (to.HasValue)
            query = query.Where(x => x.EventAt <= to.Value);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.EventAt)
            .Skip(safeSkip)
            .Take(limit)
            .Select(x => new AuditLogEntryDto(
                x.Id,
                x.EventAt,
                x.EventType,
                x.EntityType,
                x.EntityId,
                x.PayloadJson,
                x.PrevHash,
                x.RowHash))
            .ToListAsync(ct);

        return new AuditLogSearchResultDto(total, safeSkip, limit, items);
    }
}
