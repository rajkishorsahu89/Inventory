using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations;

public partial class SeedAutomationPermissionsToAdminRole : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
INSERT INTO [platform].[RolePermissions] ([Id], [RoleId], [PermissionCode])
SELECT NEWID(), r.[Id], p.[PermCode]
FROM [platform].[Roles] r
CROSS JOIN (VALUES
    ('Automation.View'),   ('Automation.Manage'),
    ('AiCallAgent.View'),  ('AiCallAgent.Manage')
) AS p([PermCode])
WHERE r.[Name] = 'Admin' AND r.[IsSystem] = 1
AND NOT EXISTS (
    SELECT 1 FROM [platform].[RolePermissions] rp
    WHERE rp.[RoleId] = r.[Id] AND rp.[PermissionCode] = p.[PermCode]
);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DELETE FROM [platform].[RolePermissions]
WHERE [PermissionCode] IN ('Automation.View','Automation.Manage','AiCallAgent.View','AiCallAgent.Manage')
AND [RoleId] IN (SELECT [Id] FROM [platform].[Roles] WHERE [Name] = 'Admin' AND [IsSystem] = 1);");
    }
}
