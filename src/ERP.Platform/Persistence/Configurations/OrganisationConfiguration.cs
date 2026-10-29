using ERP.Platform.Organisations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class OrganisationConfiguration : IEntityTypeConfiguration<Organisation>
{
    public void Configure(EntityTypeBuilder<Organisation> builder)
    {
        builder.ToTable("Organisations");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Name).HasMaxLength(200).IsRequired();
        builder.Property(o => o.Pan).HasMaxLength(10);
        builder.Property(o => o.Tan).HasMaxLength(10);
        builder.Property(o => o.RegisteredAddress).HasMaxLength(500);
        builder.Property(o => o.DefaultGstPct).HasColumnType("decimal(5,2)");
        builder.Property(o => o.Phone).HasMaxLength(30);
        builder.Property(o => o.Email).HasMaxLength(200);
        builder.Property(o => o.Website).HasMaxLength(300);
    }
}
