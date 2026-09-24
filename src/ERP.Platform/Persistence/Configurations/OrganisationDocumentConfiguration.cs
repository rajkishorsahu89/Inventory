using ERP.Platform.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class OrganisationDocumentConfiguration : IEntityTypeConfiguration<OrganisationDocument>
{
    public void Configure(EntityTypeBuilder<OrganisationDocument> builder)
    {
        builder.ToTable("OrganisationDocuments");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.FileName).HasMaxLength(255).IsRequired();
        builder.Property(d => d.ContentType).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.StorageKey).HasMaxLength(500).IsRequired();

        builder.HasIndex(d => new { d.TenantId, d.UploadedAt });
        builder.HasIndex(d => new { d.TenantId, d.RootDocumentId });
    }
}
