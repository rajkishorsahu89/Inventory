using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Sales.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnsAndDunningAndSla : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // FulfilledQty on SalesOrderLines
            migrationBuilder.AddColumn<int>(
                name: "FulfilledQty",
                schema: "sales",
                table: "SalesOrderLines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // SLA columns on SupportTickets
            migrationBuilder.AddColumn<DateTime>(
                name: "SlaResponseDue",
                schema: "sales",
                table: "SupportTickets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SlaResolutionDue",
                schema: "sales",
                table: "SupportTickets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SlaBreached",
                schema: "sales",
                table: "SupportTickets",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "EscalationLevel",
                schema: "sales",
                table: "SupportTickets",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // SalesReturns table
            migrationBuilder.CreateTable(
                name: "SalesReturns",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReturnNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SalesOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SoNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CustomerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ReturnDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                },
                constraints: table => { table.PrimaryKey("PK_SalesReturns", x => x.Id); });

            migrationBuilder.CreateTable(
                name: "SalesReturnLines",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SalesReturnId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Qty = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesReturnLines", x => x.Id);
                    table.ForeignKey("FK_SalesReturnLines_SalesReturns_SalesReturnId",
                        x => x.SalesReturnId, "SalesReturns", "Id", onDelete: ReferentialAction.Cascade, principalSchema: "sales");
                });

            migrationBuilder.CreateIndex("IX_SalesReturnLines_SalesReturnId", schema: "sales", table: "SalesReturnLines", column: "SalesReturnId");

            // DunningNotices table
            migrationBuilder.CreateTable(
                name: "DunningNotices",
                schema: "sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NoticeNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OutstandingAmount = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DaysOverdue = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    SentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                },
                constraints: table => { table.PrimaryKey("PK_DunningNotices", x => x.Id); });

            migrationBuilder.CreateIndex("IX_DunningNotices_InvoiceId", schema: "sales", table: "DunningNotices", column: "InvoiceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "DunningNotices", schema: "sales");
            migrationBuilder.DropTable(name: "SalesReturnLines", schema: "sales");
            migrationBuilder.DropTable(name: "SalesReturns", schema: "sales");
            migrationBuilder.DropColumn(name: "EscalationLevel", schema: "sales", table: "SupportTickets");
            migrationBuilder.DropColumn(name: "SlaBreached", schema: "sales", table: "SupportTickets");
            migrationBuilder.DropColumn(name: "SlaResolutionDue", schema: "sales", table: "SupportTickets");
            migrationBuilder.DropColumn(name: "SlaResponseDue", schema: "sales", table: "SupportTickets");
            migrationBuilder.DropColumn(name: "FulfilledQty", schema: "sales", table: "SalesOrderLines");
        }
    }
}
