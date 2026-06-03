using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHumanReviewBatchIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BatchId",
                table: "human_review_decisions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "human_review_batch_operations",
                columns: table => new
                {
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Justification = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ReviewDurationMs = table.Column<int>(type: "integer", nullable: false),
                    OverrideFlag = table.Column<bool>(type: "boolean", nullable: false),
                    RequestIdsJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_human_review_batch_operations", x => x.BatchId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_human_review_decisions_BatchId",
                table: "human_review_decisions",
                column: "BatchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "human_review_batch_operations");

            migrationBuilder.DropIndex(
                name: "IX_human_review_decisions_BatchId",
                table: "human_review_decisions");

            migrationBuilder.DropColumn(
                name: "BatchId",
                table: "human_review_decisions");
        }
    }
}
