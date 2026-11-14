using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Modules.Crm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InboxPhase5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // These columns/tables may already exist on databases migrated via
            // InboxPhase5_DropColumnDefaults (which predates this migration in timestamp
            // order). Use conditional SQL so this migration is idempotent.
            migrationBuilder.Sql(@"
                IF COL_LENGTH('crm.ConversationMessages', 'IsNote') IS NULL
                    ALTER TABLE [crm].[ConversationMessages] ADD [IsNote] bit NOT NULL DEFAULT 0;

                IF COL_LENGTH('crm.ConversationMessages', 'DeliveryStatus') IS NULL
                    ALTER TABLE [crm].[ConversationMessages] ADD [DeliveryStatus] nvarchar(10) NOT NULL DEFAULT 'Sent';

                IF COL_LENGTH('crm.ConversationMessages', 'ExternalMessageId') IS NULL
                    ALTER TABLE [crm].[ConversationMessages] ADD [ExternalMessageId] nvarchar(200) NULL;

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_ConversationMessages_ExternalMessageId'
                      AND object_id = OBJECT_ID('crm.ConversationMessages')
                )
                    CREATE INDEX [IX_ConversationMessages_ExternalMessageId]
                        ON [crm].[ConversationMessages] ([ExternalMessageId])
                        WHERE [ExternalMessageId] IS NOT NULL;
            ");

            migrationBuilder.Sql(@"
                IF NOT EXISTS (
                    SELECT 1 FROM sys.objects
                    WHERE object_id = OBJECT_ID(N'crm.WhatsAppMessageTemplates') AND type = 'U'
                )
                BEGIN
                    CREATE TABLE [crm].[WhatsAppMessageTemplates] (
                        [Id]       uniqueidentifier NOT NULL,
                        [Name]     nvarchar(200)    NOT NULL,
                        [Language] nvarchar(20)     NOT NULL,
                        [Category] nvarchar(30)     NOT NULL,
                        [BodyText] nvarchar(2000)   NOT NULL,
                        [IsActive] bit              NOT NULL,
                        [TenantId] uniqueidentifier NOT NULL,
                        CONSTRAINT [PK_WhatsAppMessageTemplates] PRIMARY KEY ([Id])
                    );
                    CREATE INDEX [IX_WhatsAppMessageTemplates_TenantId]
                        ON [crm].[WhatsAppMessageTemplates] ([TenantId]);
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF OBJECT_ID(N'crm.WhatsAppMessageTemplates') IS NOT NULL
                    DROP TABLE [crm].[WhatsAppMessageTemplates];

                IF EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_ConversationMessages_ExternalMessageId'
                      AND object_id = OBJECT_ID('crm.ConversationMessages')
                )
                    DROP INDEX [IX_ConversationMessages_ExternalMessageId]
                        ON [crm].[ConversationMessages];

                IF COL_LENGTH('crm.ConversationMessages', 'ExternalMessageId') IS NOT NULL
                    ALTER TABLE [crm].[ConversationMessages] DROP COLUMN [ExternalMessageId];

                IF COL_LENGTH('crm.ConversationMessages', 'DeliveryStatus') IS NOT NULL
                    ALTER TABLE [crm].[ConversationMessages] DROP COLUMN [DeliveryStatus];

                IF COL_LENGTH('crm.ConversationMessages', 'IsNote') IS NOT NULL
                    ALTER TABLE [crm].[ConversationMessages] DROP COLUMN [IsNote];
            ");
        }
    }
}
