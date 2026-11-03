using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Tax.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProofDocumentReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RejectionNote",
                schema: "tax",
                table: "TaxProofDocuments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewStatus",
                schema: "tax",
                table: "TaxProofDocuments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                schema: "tax",
                table: "TaxProofDocuments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedByUserId",
                schema: "tax",
                table: "TaxProofDocuments",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejectionNote",
                schema: "tax",
                table: "TaxProofDocuments");

            migrationBuilder.DropColumn(
                name: "ReviewStatus",
                schema: "tax",
                table: "TaxProofDocuments");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                schema: "tax",
                table: "TaxProofDocuments");

            migrationBuilder.DropColumn(
                name: "ReviewedByUserId",
                schema: "tax",
                table: "TaxProofDocuments");
        }
    }
}
