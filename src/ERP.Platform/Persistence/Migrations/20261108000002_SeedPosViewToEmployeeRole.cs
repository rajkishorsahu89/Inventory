using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Platform.Persistence.Migrations;

public partial class SeedPosViewToEmployeeRole : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
INSERT INTO [platform].[RolePermissions] ([Id], [RoleId], [PermissionCode])
SELECT NEWID(), r.[Id], 'Pos.View'
FROM [platform].[Roles] r
WHERE r.[Name] = 'Employee' AND r.[IsSystem] = 1
AND NOT EXISTS (
    SELECT 1 FROM [platform].[RolePermissions] rp
    WHERE rp.[RoleId] = r.[Id] AND rp.[PermissionCode] = 'Pos.View'
);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
DELETE FROM [platform].[RolePermissions]
WHERE [PermissionCode] = 'Pos.View'
AND [RoleId] IN (SELECT [Id] FROM [platform].[Roles] WHERE [Name] = 'Employee' AND [IsSystem] = 1);");
    }
}
