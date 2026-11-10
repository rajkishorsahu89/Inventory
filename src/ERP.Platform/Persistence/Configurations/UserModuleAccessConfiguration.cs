using ERP.Platform.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class UserModuleAccessConfiguration : IEntityTypeConfiguration<UserModuleAccess>
{
    public void Configure(EntityTypeBuilder<UserModuleAccess> builder)
    {
        builder.ToTable("UserModuleAccess");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.ModuleCode).IsRequired().HasMaxLength(50);
        builder.HasIndex(u => new { u.UserId, u.OrganisationId, u.ModuleCode }).IsUnique();
    }
}
