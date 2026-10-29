using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Contracts.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContractSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SignatureData",
                schema: "contracts",
                table: "Contracts",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignatureName",
                schema: "contracts",
                table: "Contracts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SignatureType",
                schema: "contracts",
                table: "Contracts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SignedAt",
                schema: "contracts",
                table: "Contracts",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SignatureData",
                schema: "contracts",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "SignatureName",
                schema: "contracts",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "SignatureType",
                schema: "contracts",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "SignedAt",
                schema: "contracts",
                table: "Contracts");
        }
    }
}
