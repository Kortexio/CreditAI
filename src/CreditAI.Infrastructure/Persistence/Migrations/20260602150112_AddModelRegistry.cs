using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddModelRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "model_registry_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Segment = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValidationSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ApprovalNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_registry_entries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_model_registry_entries_CreatedAt",
                table: "model_registry_entries",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_model_registry_entries_Segment_ModelVersion",
                table: "model_registry_entries",
                columns: new[] { "Segment", "ModelVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_model_registry_entries_Segment_Status",
                table: "model_registry_entries",
                columns: new[] { "Segment", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "model_registry_entries");
        }
    }
}
