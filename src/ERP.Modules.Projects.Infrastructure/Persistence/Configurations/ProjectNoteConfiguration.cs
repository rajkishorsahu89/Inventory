using ERP.Modules.Projects.Domain.Notes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Configurations;

public class ProjectNoteConfiguration : IEntityTypeConfiguration<ProjectNote>
{
    public void Configure(EntityTypeBuilder<ProjectNote> builder)
    {
        builder.ToTable("ProjectNotes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Text).HasMaxLength(5000).IsRequired();
        builder.Property(n => n.AuthorName).HasMaxLength(200).IsRequired().HasDefaultValue("");

        builder.HasIndex(n => n.TenantId);
        builder.HasIndex(n => n.ProjectId);
    }
}
