using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Contracts.Infrastructure.Migrations
{
    public partial class AddApprovalWorkflow : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContractApprovalPolicies",
                schema: "contracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    RequireAboveValue = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_ContractApprovalPolicies", x => x.Id));

            migrationBuilder.CreateTable(
                name: "ContractApprovalSteps",
                schema: "contracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PolicyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    ApproverName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ApproverEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractApprovalSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractApprovalSteps_ContractApprovalPolicies_PolicyId",
                        column: x => x.PolicyId,
                        principalSchema: "contracts",
                        principalTable: "ContractApprovalPolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ContractApprovals",
                schema: "contracts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContractId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecidedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_ContractApprovals", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_ContractApprovalPolicies_TenantId",
                schema: "contracts",
                table: "ContractApprovalPolicies",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ContractApprovalSteps_PolicyId",
                schema: "contracts",
                table: "ContractApprovalSteps",
                column: "PolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractApprovals_ContractId",
                schema: "contracts",
                table: "ContractApprovals",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractApprovals_TenantId_Status",
                schema: "contracts",
                table: "ContractApprovals",
                columns: new[] { "TenantId", "Status" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ContractApprovals", schema: "contracts");
            migrationBuilder.DropTable(name: "ContractApprovalSteps", schema: "contracts");
            migrationBuilder.DropTable(name: "ContractApprovalPolicies", schema: "contracts");
        }
    }
}
