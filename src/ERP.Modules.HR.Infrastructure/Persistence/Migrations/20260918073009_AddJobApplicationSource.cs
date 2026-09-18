using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.HR.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddJobApplicationSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing rows predate source tracking entirely — "Other" rather than
            // an empty string, since Source is stored via HasConversion<string>()
            // and EF would throw materializing a stored value that isn't a real
            // ApplicationSource member name.
            migrationBuilder.AddColumn<string>(
                name: "Source",
                schema: "hr",
                table: "JobApplication",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Other");

            migrationBuilder.AddColumn<string>(
                name: "SourceDetail",
                schema: "hr",
                table: "JobApplication",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                schema: "hr",
                table: "JobApplication");

            migrationBuilder.DropColumn(
                name: "SourceDetail",
                schema: "hr",
                table: "JobApplication");
        }
    }
}
