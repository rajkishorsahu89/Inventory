using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttachmentToMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // These columns may already exist on databases migrated via
            // InboxPhase5_DropColumnDefaults (which predates this migration in timestamp
            // order). Use conditional SQL so this migration is idempotent.
            migrationBuilder.Sql(@"
                IF COLUMNPROPERTY(OBJECT_ID('crm.ConversationMessages'), 'Body', 'IsNullable') = 0
                    ALTER TABLE [crm].[ConversationMessages] ALTER COLUMN [Body] nvarchar(4000) NULL;

                IF COL_LENGTH('crm.ConversationMessages', 'AttachmentType') IS NULL
                    ALTER TABLE [crm].[ConversationMessages] ADD [AttachmentType] nvarchar(20) NULL;

                IF COL_LENGTH('crm.ConversationMessages', 'AttachmentUrl') IS NULL
                    ALTER TABLE [crm].[ConversationMessages] ADD [AttachmentUrl] nvarchar(2000) NULL;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF COL_LENGTH('crm.ConversationMessages', 'AttachmentType') IS NOT NULL
                    ALTER TABLE [crm].[ConversationMessages] DROP COLUMN [AttachmentType];

                IF COL_LENGTH('crm.ConversationMessages', 'AttachmentUrl') IS NOT NULL
                    ALTER TABLE [crm].[ConversationMessages] DROP COLUMN [AttachmentUrl];
            ");
        }
    }
}
