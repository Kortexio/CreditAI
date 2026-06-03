using CreditAI.Infrastructure.Persistence.Migrations;

namespace CreditAI.IntegrationTests;

public sealed class AuditLogGuardrailTests
{
    [Fact]
    public void HardenAuditLogMigration_ShouldContainUpdateDeleteBlockTriggers()
    {
        var migrationType = typeof(HardenAuditLogImmutability);
        var migrationPath = Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "CreditAI.Infrastructure", "Persistence", "Migrations",
            "20260602080258_HardenAuditLogImmutability.cs");
        migrationPath = Path.GetFullPath(migrationPath);

        Assert.True(File.Exists(migrationPath), $"Migration file not found: {migrationPath}");
        var content = File.ReadAllText(migrationPath);

        Assert.Contains("prevent_audit_log_mutation", content, StringComparison.Ordinal);
        Assert.Contains("BEFORE UPDATE ON audit_log", content, StringComparison.Ordinal);
        Assert.Contains("BEFORE DELETE ON audit_log", content, StringComparison.Ordinal);
    }
}
