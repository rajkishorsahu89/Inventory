using ERP.Platform.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class SavedEmailTemplateConfiguration : IEntityTypeConfiguration<SavedEmailTemplate>
{
    public void Configure(EntityTypeBuilder<SavedEmailTemplate> builder)
    {
        builder.ToTable("SavedEmailTemplates");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Category).HasMaxLength(100).IsRequired().HasDefaultValue("General");
        builder.Property(t => t.Subject).HasMaxLength(500).IsRequired();
        builder.Property(t => t.Body).IsRequired();

        builder.HasIndex(t => t.TenantId);
    }
}
