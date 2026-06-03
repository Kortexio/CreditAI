namespace CreditAI.Application.Abstractions;

public interface IAuditLogService
{
    Task<AuditLogSearchResultDto> SearchAsync(
        string? eventType,
        Guid? entityId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int skip,
        int take,
        CancellationToken ct);
}

public sealed record AuditLogEntryDto(
    long Id,
    DateTimeOffset EventAt,
    string EventType,
    string EntityType,
    Guid EntityId,
    string PayloadJson,
    string? PrevHash,
    string RowHash
);

public sealed record AuditLogSearchResultDto(
    int TotalCount,
    int Skip,
    int Take,
    IReadOnlyList<AuditLogEntryDto> Items
);
