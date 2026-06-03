using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace CreditAI.IntegrationTests.Postgres;

[Collection("Postgres")]
[Trait("Category", "Postgres")]
public sealed class AuditLogPostgresImmutabilityTests
{
    private readonly PostgresTestFixture _fixture;

    public AuditLogPostgresImmutabilityTests(PostgresTestFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task AuditLog_UpdateAndDelete_ShouldBeBlockedByPostgresTriggers()
    {
        Skip.IfNot(_fixture.IsAvailable, "Docker is required for PostgreSQL regulatory tests.");
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseNpgsql(_fixture.ConnectionString)
            .Options;

        await using var db = new CreditAiDbContext(options);
        await db.Database.MigrateAsync();

        db.AuditLogs.Add(new AuditLogEntity
        {
            EventAt = DateTimeOffset.UtcNow,
            EventType = "TEST_AUDIT_EVENT",
            EntityType = "CreditRequest",
            EntityId = Guid.NewGuid(),
            PayloadJson = "{}",
            RowHash = "test-row-hash"
        });
        await db.SaveChangesAsync();

        var auditId = await db.AuditLogs.Select(x => x.Id).SingleAsync();

        var updateException = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync(
                "UPDATE audit_log SET event_type = 'TAMPERED' WHERE id = {0}",
                auditId));

        Assert.Contains("append-only", updateException.MessageText, StringComparison.OrdinalIgnoreCase);

        var deleteException = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync(
                "DELETE FROM audit_log WHERE id = {0}",
                auditId));

        Assert.Contains("append-only", deleteException.MessageText, StringComparison.OrdinalIgnoreCase);
    }
}
