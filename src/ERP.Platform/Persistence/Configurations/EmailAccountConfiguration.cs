using ERP.Platform.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class EmailAccountConfiguration : IEntityTypeConfiguration<EmailAccount>
{
    public void Configure(EntityTypeBuilder<EmailAccount> builder)
    {
        builder.ToTable("EmailAccounts");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Name).HasMaxLength(200).IsRequired();
        builder.Property(a => a.FromDisplayName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Service).HasMaxLength(100);
        builder.Property(a => a.Domain).HasMaxLength(200);
        // Every account created before this field existed was, definitionally,
        // being used for outgoing mail — true is the correct backfill, not EF's
        // usual false default for a new NOT NULL bool column.
        builder.Property(a => a.EnableOutgoing).HasDefaultValue(true);

        builder.HasIndex(a => a.TenantId);
    }
}
