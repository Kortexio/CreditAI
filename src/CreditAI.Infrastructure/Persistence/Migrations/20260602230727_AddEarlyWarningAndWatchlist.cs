using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEarlyWarningAndWatchlist : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "early_warning_signals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    SignalType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Severity = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    EvidenceJson = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_early_warning_signals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "watchlist_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    EscalatedToHumanReview = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_watchlist_entries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_early_warning_signals_CreatedAt",
                table: "early_warning_signals",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_early_warning_signals_RequestId",
                table: "early_warning_signals",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_early_warning_signals_RequestId_SignalType",
                table: "early_warning_signals",
                columns: new[] { "RequestId", "SignalType" });

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_entries_RequestId",
                table: "watchlist_entries",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_watchlist_entries_Status_CreatedAt",
                table: "watchlist_entries",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "early_warning_signals");

            migrationBuilder.DropTable(
                name: "watchlist_entries");
        }
    }
}
