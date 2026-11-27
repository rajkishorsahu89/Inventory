using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Assets.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTransferApprovalPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssetTransferApprovalPolicies",
                schema: "assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    RequireAboveValue = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetTransferApprovalPolicies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssetTransferApprovalChainSteps",
                schema: "assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PolicyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    ApproverName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ApproverEmail = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetTransferApprovalChainSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetTransferApprovalChainSteps_AssetTransferApprovalPolicies_PolicyId",
                        column: x => x.PolicyId,
                        principalSchema: "assets",
                        principalTable: "AssetTransferApprovalPolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetTransferApprovalChainSteps_PolicyId",
                schema: "assets",
                table: "AssetTransferApprovalChainSteps",
                column: "PolicyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetTransferApprovalChainSteps",
                schema: "assets");

            migrationBuilder.DropTable(
                name: "AssetTransferApprovalPolicies",
                schema: "assets");
        }
    }
}
