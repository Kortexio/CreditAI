using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddModelPromotionAndBacktesting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "FairnessPassed",
                table: "model_registry_entries",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "IndependentValidatedBy",
                table: "model_registry_entries",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MetricsJson",
                table: "model_registry_entries",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ModelCardUri",
                table: "model_registry_entries",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "model_backtest_reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModelRegistryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Segment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Auc = table.Column<double>(type: "double precision", nullable: false),
                    Gini = table.Column<double>(type: "double precision", nullable: false),
                    Brier = table.Column<double>(type: "double precision", nullable: false),
                    ObservedDefaultRate = table.Column<decimal>(type: "numeric", nullable: false),
                    PredictedDefaultRate = table.Column<decimal>(type: "numeric", nullable: false),
                    Pass = table.Column<bool>(type: "boolean", nullable: false),
                    RunBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    RunAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_backtest_reports", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_model_backtest_reports_ModelRegistryId",
                table: "model_backtest_reports",
                column: "ModelRegistryId");

            migrationBuilder.CreateIndex(
                name: "IX_model_backtest_reports_RunAt",
                table: "model_backtest_reports",
                column: "RunAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "model_backtest_reports");

            migrationBuilder.DropColumn(
                name: "FairnessPassed",
                table: "model_registry_entries");

            migrationBuilder.DropColumn(
                name: "IndependentValidatedBy",
                table: "model_registry_entries");

            migrationBuilder.DropColumn(
                name: "MetricsJson",
                table: "model_registry_entries");

            migrationBuilder.DropColumn(
                name: "ModelCardUri",
                table: "model_registry_entries");
        }
    }
}
