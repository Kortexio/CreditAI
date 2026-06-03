using System.Security.Cryptography;
using System.Text;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Audit;

internal static class AuditLogChainHelper
{
    public static async Task AppendAsync(
        CreditAiDbContext dbContext,
        string eventType,
        string entityType,
        Guid entityId,
        string payloadJson,
        CancellationToken ct)
    {
        var prevHash = await GetPreviousRowHashAsync(dbContext, ct);
        var rowHash = ComputeHash($"{prevHash}|{payloadJson}|{eventType}|{entityId}|{DateTimeOffset.UtcNow:O}");

        dbContext.AuditLogs.Add(new AuditLogEntity
        {
            EventAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            EntityType = entityType,
            EntityId = entityId,
            PayloadJson = payloadJson,
            PrevHash = prevHash,
            RowHash = rowHash
        });
    }

    private static async Task<string?> GetPreviousRowHashAsync(CreditAiDbContext dbContext, CancellationToken ct)
    {
        var pending = dbContext.ChangeTracker.Entries<AuditLogEntity>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity)
            .LastOrDefault();

        if (pending is not null)
            return pending.RowHash;

        return await dbContext.AuditLogs
            .OrderByDescending(x => x.Id)
            .Select(x => x.RowHash)
            .FirstOrDefaultAsync(ct);
    }

    private static string ComputeHash(string content)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
