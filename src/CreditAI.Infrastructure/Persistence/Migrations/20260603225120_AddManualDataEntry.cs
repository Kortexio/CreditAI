using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddManualDataEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "manual_provider_data",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ValuesJson = table.Column<string>(type: "jsonb", nullable: false),
                    EnteredBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Justification = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    EnteredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_manual_provider_data", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "provider_integration_outcomes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ApiSuccess = table.Column<bool>(type: "boolean", nullable: false),
                    OutcomeReason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    FailureReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    MetricsJson = table.Column<string>(type: "jsonb", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_provider_integration_outcomes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_manual_provider_data_RequestId_SourceKey",
                table: "manual_provider_data",
                columns: new[] { "RequestId", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_provider_integration_outcomes_RequestId_SourceKey",
                table: "provider_integration_outcomes",
                columns: new[] { "RequestId", "SourceKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "manual_provider_data");

            migrationBuilder.DropTable(
                name: "provider_integration_outcomes");
        }
    }
}
