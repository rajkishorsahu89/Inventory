using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedModulePermissionsToAdminRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Grant the 12 new operational-module permissions to every Admin system role
            // that doesn't already have them. These codes were added to the ENTERPRISE plan
            // in PlanCatalog and are required by the new [RequirePermission] attributes on
            // the matching controllers.
            migrationBuilder.Sql(@"
INSERT INTO [platform].[RolePermissions] ([Id], [RoleId], [PermissionCode])
SELECT NEWID(), r.[Id], p.[PermCode]
FROM [platform].[Roles] r
CROSS JOIN (VALUES
    ('Inventory.View'),   ('Inventory.Manage'),
    ('Purchasing.View'),  ('Purchasing.Manage'),
    ('Sales.View'),       ('Sales.Manage'),
    ('Quality.View'),     ('Quality.Manage'),
    ('Finance.View'),     ('Finance.Manage'),
    ('Production.View'),  ('Production.Manage'),
    ('Pos.View'),         ('Pos.Manage'),
    ('FixedAsset.View'),  ('FixedAsset.Manage'),
    ('Contract.View'),    ('Contract.Manage'),
    ('Maintenance.View'), ('Maintenance.Manage'),
    ('Subscription.View'),('Subscription.Manage'),
    ('Workflow.View'),    ('Workflow.Manage')
) AS p([PermCode])
WHERE r.[Name] = 'Admin' AND r.[IsSystem] = 1
AND NOT EXISTS (
    SELECT 1 FROM [platform].[RolePermissions] rp
    WHERE rp.[RoleId] = r.[Id] AND rp.[PermissionCode] = p.[PermCode]
);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
DELETE FROM [platform].[RolePermissions]
WHERE [PermissionCode] IN (
    'Inventory.View', 'Inventory.Manage',
    'Purchasing.View', 'Purchasing.Manage',
    'Sales.View', 'Sales.Manage',
    'Quality.View', 'Quality.Manage',
    'Finance.View', 'Finance.Manage',
    'Production.View', 'Production.Manage',
    'Pos.View', 'Pos.Manage',
    'FixedAsset.View', 'FixedAsset.Manage',
    'Contract.View', 'Contract.Manage',
    'Maintenance.View', 'Maintenance.Manage',
    'Subscription.View', 'Subscription.Manage',
    'Workflow.View', 'Workflow.Manage'
)
AND [RoleId] IN (
    SELECT [Id] FROM [platform].[Roles] WHERE [Name] = 'Admin' AND [IsSystem] = 1
);");
        }
    }
}
