using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentExtractions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "document_extractions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceKey = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    FileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ExtractedText = table.Column<string>(type: "text", nullable: false),
                    ExtractedFieldsJson = table.Column<string>(type: "jsonb", nullable: false),
                    PayloadJson = table.Column<string>(type: "jsonb", nullable: false),
                    OcrConfidence = table.Column<double>(type: "double precision", nullable: false),
                    ParsingConfidence = table.Column<double>(type: "double precision", nullable: false),
                    ParsingError = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Justification = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    EnteredBy = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_extractions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_document_extractions_RequestId",
                table: "document_extractions",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_document_extractions_RequestId_SourceKey_CreatedAt",
                table: "document_extractions",
                columns: new[] { "RequestId", "SourceKey", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "document_extractions");
        }
    }
}
