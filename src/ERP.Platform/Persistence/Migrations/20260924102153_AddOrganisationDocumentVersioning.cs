using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganisationDocumentVersioning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // RootDocumentId can't get a single static default like VersionNumber can
            // — each existing row needs its OWN Id as its RootDocumentId (it's the
            // first, and so far only, version of itself), not a shared placeholder
            // that would collapse every pre-existing document into one fake version
            // chain and make GetAll's "highest VersionNumber per RootDocumentId"
            // grouping silently hide all but one of them. So: add nullable, backfill
            // per-row from Id, then tighten to NOT NULL.
            migrationBuilder.AddColumn<Guid>(
                name: "RootDocumentId",
                schema: "platform",
                table: "OrganisationDocuments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE [platform].[OrganisationDocuments] SET [RootDocumentId] = [Id] WHERE [RootDocumentId] IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "RootDocumentId",
                schema: "platform",
                table: "OrganisationDocuments",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VersionNumber",
                schema: "platform",
                table: "OrganisationDocuments",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_OrganisationDocuments_TenantId_RootDocumentId",
                schema: "platform",
                table: "OrganisationDocuments",
                columns: new[] { "TenantId", "RootDocumentId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrganisationDocuments_TenantId_RootDocumentId",
                schema: "platform",
                table: "OrganisationDocuments");

            migrationBuilder.DropColumn(
                name: "RootDocumentId",
                schema: "platform",
                table: "OrganisationDocuments");

            migrationBuilder.DropColumn(
                name: "VersionNumber",
                schema: "platform",
                table: "OrganisationDocuments");
        }
    }
}
