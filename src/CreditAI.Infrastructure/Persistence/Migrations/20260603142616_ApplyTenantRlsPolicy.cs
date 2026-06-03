using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ApplyTenantRlsPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE OR REPLACE FUNCTION creditai_current_tenant_id()
                RETURNS uuid AS $$
                BEGIN
                  RETURN NULLIF(current_setting('app.tenant_id', true), '')::uuid;
                EXCEPTION
                  WHEN others THEN
                    RETURN NULL;
                END;
                $$ LANGUAGE plpgsql STABLE;
                """);

            migrationBuilder.Sql("ALTER TABLE credit_requests ENABLE ROW LEVEL SECURITY;");

            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                  IF NOT EXISTS (
                    SELECT 1 FROM pg_policies
                    WHERE tablename = 'credit_requests'
                      AND policyname = 'credit_requests_tenant_isolation') THEN
                    CREATE POLICY credit_requests_tenant_isolation ON credit_requests
                      USING ("TenantId" = creditai_current_tenant_id());
                  END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP POLICY IF EXISTS credit_requests_tenant_isolation ON credit_requests;");
            migrationBuilder.Sql("ALTER TABLE credit_requests DISABLE ROW LEVEL SECURITY;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS creditai_current_tenant_id();");
        }
    }
}
