using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedSalesApprovePermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sales.Approve was used in SalesController but never added to PlanCatalog,
            // so it did not appear in the Role Permissions UI and could not be granted.
            // Grant it now to every system Admin role that doesn't already have it.
            migrationBuilder.Sql(@"
INSERT INTO [platform].[RolePermissions] ([Id], [RoleId], [PermissionCode])
SELECT NEWID(), r.[Id], 'Sales.Approve'
FROM [platform].[Roles] r
WHERE r.[Name] = 'Admin' AND r.[IsSystem] = 1
AND NOT EXISTS (
    SELECT 1 FROM [platform].[RolePermissions] rp
    WHERE rp.[RoleId] = r.[Id] AND rp.[PermissionCode] = 'Sales.Approve'
);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DELETE FROM [platform].[RolePermissions]
WHERE [PermissionCode] = 'Sales.Approve'
AND [RoleId] IN (
    SELECT [Id] FROM [platform].[Roles] WHERE [Name] = 'Admin' AND [IsSystem] = 1
);");
        }
    }
}
