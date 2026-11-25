using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Channel).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.ExternalId).HasMaxLength(500).IsRequired();
        builder.Property(c => c.ContactName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.AssignedAgentName).HasMaxLength(200);

        builder.HasIndex(c => c.TenantId);
        builder.HasIndex(c => new { c.TenantId, c.Channel, c.ExternalId }).IsUnique();
        builder.HasIndex(c => new { c.TenantId, c.LastMessageAt });

        builder.HasMany(c => c.Messages)
               .WithOne()
               .HasForeignKey(m => m.ConversationId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Labels)
               .WithMany()
               .UsingEntity(j => j.ToTable("ConversationLabelAssignments"));
    }
}

public class ConversationLabelConfiguration : IEntityTypeConfiguration<ConversationLabel>
{
    public void Configure(EntityTypeBuilder<ConversationLabel> builder)
    {
        builder.ToTable("ConversationLabels");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Name).HasMaxLength(50).IsRequired();
        builder.Property(l => l.Color).HasMaxLength(20).IsRequired();
        builder.HasIndex(l => l.TenantId);
    }
}

public class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        builder.ToTable("ConversationMessages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Direction).HasConversion<string>().HasMaxLength(10);
        builder.Property(m => m.Body).HasMaxLength(4000).IsRequired(false);
        builder.Property(m => m.SenderName).HasMaxLength(200).IsRequired();
        builder.Property(m => m.AttachmentUrl).HasMaxLength(2000);
        builder.Property(m => m.AttachmentType).HasMaxLength(20);
        builder.Property(m => m.DeliveryStatus).HasConversion<string>().HasMaxLength(10);
        builder.Property(m => m.ExternalMessageId).HasMaxLength(200);
        builder.HasIndex(m => m.ExternalMessageId).HasFilter("[ExternalMessageId] IS NOT NULL");

        builder.HasIndex(m => new { m.ConversationId, m.SentAt });
    }
}

public class WhatsAppMessageTemplateConfiguration : IEntityTypeConfiguration<WhatsAppMessageTemplate>
{
    public void Configure(EntityTypeBuilder<WhatsAppMessageTemplate> builder)
    {
        builder.ToTable("WhatsAppMessageTemplates");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Channel).HasMaxLength(30).IsRequired().HasDefaultValue("WhatsApp");
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Language).HasMaxLength(20).IsRequired();
        builder.Property(t => t.Category).HasMaxLength(30).IsRequired();
        builder.Property(t => t.BodyText).HasMaxLength(2000).IsRequired();
        builder.Property(t => t.MetaTemplateId).HasMaxLength(100);
        builder.Property(t => t.ButtonsJson).HasMaxLength(2000);
        builder.Property(t => t.LastSyncedAt);
        builder.HasIndex(t => t.TenantId);
        builder.HasIndex(t => new { t.TenantId, t.Channel });
        builder.HasIndex(t => new { t.TenantId, t.MetaTemplateId });
    }
}
