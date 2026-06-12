using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIberianMarketAndProviders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApplicantMarket",
                table: "credit_requests",
                type: "character varying(5)",
                maxLength: 5,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SubjectTaxId",
                table: "credit_requests",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApplicantMarket",
                table: "credit_requests");

            migrationBuilder.DropColumn(
                name: "SubjectTaxId",
                table: "credit_requests");
        }
    }
}
