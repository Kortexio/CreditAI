using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAmlAndSolvency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "aml_cases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RiskRating = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SanctionsHit = table.Column<bool>(type: "boolean", nullable: false),
                    PepFlag = table.Column<bool>(type: "boolean", nullable: false),
                    ScreeningRefsJson = table.Column<string>(type: "jsonb", nullable: false),
                    UifReported = table.Column<bool>(type: "boolean", nullable: false),
                    UifReportRef = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_aml_cases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "solvency_assessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    IncomeVerified = table.Column<decimal>(type: "numeric", nullable: false),
                    TotalCharges = table.Column<decimal>(type: "numeric", nullable: false),
                    Dsti = table.Column<decimal>(type: "numeric", nullable: false),
                    Lti = table.Column<decimal>(type: "numeric", nullable: false),
                    StressRateBps = table.Column<int>(type: "integer", nullable: false),
                    StressPass = table.Column<bool>(type: "boolean", nullable: false),
                    MethodNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_solvency_assessments", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_aml_cases_CreatedAt",
                table: "aml_cases",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_aml_cases_RequestId",
                table: "aml_cases",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_solvency_assessments_CreatedAt",
                table: "solvency_assessments",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_solvency_assessments_RequestId",
                table: "solvency_assessments",
                column: "RequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "aml_cases");

            migrationBuilder.DropTable(
                name: "solvency_assessments");
        }
    }
}
