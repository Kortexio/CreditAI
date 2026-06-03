using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChallengerAndDriftMonitoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "model_drift_alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Segment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PsiScore = table.Column<double>(type: "double precision", nullable: false),
                    PdDivergence = table.Column<double>(type: "double precision", nullable: false),
                    FeaturePsiJson = table.Column<string>(type: "jsonb", nullable: false),
                    AlertLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ChallengerVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_drift_alerts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "model_drift_baselines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Segment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MetricKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ExpectedDistributionJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_drift_baselines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "model_score_observations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Segment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DebtRatio = table.Column<double>(type: "double precision", nullable: false),
                    IncomeStability = table.Column<double>(type: "double precision", nullable: false),
                    ExternalIncidents = table.Column<double>(type: "double precision", nullable: false),
                    ScorePoints = table.Column<int>(type: "integer", nullable: false),
                    Pd12m = table.Column<decimal>(type: "numeric", nullable: false),
                    ChallengerPd12m = table.Column<decimal>(type: "numeric", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_score_observations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_model_drift_alerts_CreatedAt",
                table: "model_drift_alerts",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_model_drift_alerts_RequestId",
                table: "model_drift_alerts",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_model_drift_baselines_Segment_MetricKey",
                table: "model_drift_baselines",
                columns: new[] { "Segment", "MetricKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_model_score_observations_RequestId",
                table: "model_score_observations",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_model_score_observations_Segment_CreatedAt",
                table: "model_score_observations",
                columns: new[] { "Segment", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "model_drift_alerts");

            migrationBuilder.DropTable(
                name: "model_drift_baselines");

            migrationBuilder.DropTable(
                name: "model_score_observations");
        }
    }
}
