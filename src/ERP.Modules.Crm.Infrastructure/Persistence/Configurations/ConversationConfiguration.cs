using ERP.Modules.Crm.Domain.Conversations;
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
    }
}

public class ConversationMessageConfiguration : IEntityTypeConfiguration<ConversationMessage>
{
    public void Configure(EntityTypeBuilder<ConversationMessage> builder)
    {
        builder.ToTable("ConversationMessages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Direction).HasConversion<string>().HasMaxLength(10);
        builder.Property(m => m.Body).HasMaxLength(4000).IsRequired();
        builder.Property(m => m.SenderName).HasMaxLength(200).IsRequired();

        builder.HasIndex(m => new { m.ConversationId, m.SentAt });
    }
}
