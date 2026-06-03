using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HardenAuditLogImmutability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE OR REPLACE FUNCTION prevent_audit_log_mutation()
                RETURNS trigger
                LANGUAGE plpgsql
                AS $$
                BEGIN
                    RAISE EXCEPTION 'audit_log is append-only; UPDATE/DELETE are not allowed';
                END;
                $$;
                """);

            migrationBuilder.Sql(
                """
                DROP TRIGGER IF EXISTS trg_audit_log_no_update ON audit_log;
                CREATE TRIGGER trg_audit_log_no_update
                BEFORE UPDATE ON audit_log
                FOR EACH ROW
                EXECUTE FUNCTION prevent_audit_log_mutation();
                """);

            migrationBuilder.Sql(
                """
                DROP TRIGGER IF EXISTS trg_audit_log_no_delete ON audit_log;
                CREATE TRIGGER trg_audit_log_no_delete
                BEFORE DELETE ON audit_log
                FOR EACH ROW
                EXECUTE FUNCTION prevent_audit_log_mutation();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_audit_log_no_update ON audit_log;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_audit_log_no_delete ON audit_log;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS prevent_audit_log_mutation();");
        }
    }
}
