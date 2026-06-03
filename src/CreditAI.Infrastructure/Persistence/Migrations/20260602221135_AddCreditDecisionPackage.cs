using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCreditDecisionPackage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "credit_scores",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScorePoints = table.Column<int>(type: "integer", nullable: false),
                    Pd12m = table.Column<decimal>(type: "numeric", nullable: false),
                    RiskClass = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ReasonCodesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ShapValuesJson = table.Column<string>(type: "jsonb", nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    FeatureSnapshotHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ChallengerVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ChallengerPd12m = table.Column<decimal>(type: "numeric", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credit_scores", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "credit_proposals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScoreId = table.Column<Guid>(type: "uuid", nullable: false),
                    LimitSuggested = table.Column<decimal>(type: "numeric", nullable: false),
                    TermMonths = table.Column<int>(type: "integer", nullable: false),
                    RateSpreadBps = table.Column<int>(type: "integer", nullable: false),
                    GuaranteesJson = table.Column<string>(type: "jsonb", nullable: false),
                    CovenantsJson = table.Column<string>(type: "jsonb", nullable: false),
                    NarrativeDossier = table.Column<string>(type: "text", nullable: false),
                    NarrativeGrounded = table.Column<bool>(type: "boolean", nullable: false),
                    LlmModelVersion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    AiRecommendation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    GeneratedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credit_proposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credit_proposals_credit_scores_ScoreId",
                        column: x => x.ScoreId,
                        principalTable: "credit_scores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "credit_decisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedByReviewer = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Justification = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    AiRecommendation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OverrideFlag = table.Column<bool>(type: "boolean", nullable: false),
                    ReviewDurationMs = table.Column<int>(type: "integer", nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credit_decisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_credit_decisions_credit_proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalTable: "credit_proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "applicant_explanations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DecisionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MainFactorsJson = table.Column<string>(type: "jsonb", nullable: false),
                    RightToContest = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_applicant_explanations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_applicant_explanations_credit_decisions_DecisionId",
                        column: x => x.DecisionId,
                        principalTable: "credit_decisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_applicant_explanations_DecisionId",
                table: "applicant_explanations",
                column: "DecisionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_credit_decisions_DecidedAt",
                table: "credit_decisions",
                column: "DecidedAt");

            migrationBuilder.CreateIndex(
                name: "IX_credit_decisions_ProposalId",
                table: "credit_decisions",
                column: "ProposalId");

            migrationBuilder.CreateIndex(
                name: "IX_credit_decisions_RequestId",
                table: "credit_decisions",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_credit_proposals_GeneratedAt",
                table: "credit_proposals",
                column: "GeneratedAt");

            migrationBuilder.CreateIndex(
                name: "IX_credit_proposals_RequestId",
                table: "credit_proposals",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_credit_proposals_ScoreId",
                table: "credit_proposals",
                column: "ScoreId");

            migrationBuilder.CreateIndex(
                name: "IX_credit_scores_CreatedAt",
                table: "credit_scores",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_credit_scores_RequestId",
                table: "credit_scores",
                column: "RequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "applicant_explanations");

            migrationBuilder.DropTable(
                name: "credit_decisions");

            migrationBuilder.DropTable(
                name: "credit_proposals");

            migrationBuilder.DropTable(
                name: "credit_scores");
        }
    }
}
