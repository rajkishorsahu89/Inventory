using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations;

public partial class SeedOnboardPermissionToAdminRole : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
INSERT INTO [platform].[RolePermissions] ([Id], [RoleId], [PermissionCode])
SELECT NEWID(), r.[Id], 'Employee.Onboard'
FROM [platform].[Roles] r
WHERE r.[Name] = 'Admin' AND r.[IsSystem] = 1
AND NOT EXISTS (
    SELECT 1 FROM [platform].[RolePermissions] rp
    WHERE rp.[RoleId] = r.[Id] AND rp.[PermissionCode] = 'Employee.Onboard'
);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DELETE FROM [platform].[RolePermissions]
WHERE [PermissionCode] = 'Employee.Onboard'
AND [RoleId] IN (SELECT [Id] FROM [platform].[Roles] WHERE [Name] = 'Admin' AND [IsSystem] = 1);");
    }
}
