using ERP.Modules.Projects.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Configurations;

public class TaskAttachmentConfiguration : IEntityTypeConfiguration<TaskAttachment>
{
    public void Configure(EntityTypeBuilder<TaskAttachment> builder)
    {
        builder.ToTable("TaskAttachments");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.FileName).HasMaxLength(500).IsRequired();
        builder.Property(a => a.StorageKey).HasMaxLength(1000).IsRequired();
        builder.Property(a => a.ContentType).HasMaxLength(200).IsRequired();
        builder.Property(a => a.UploadedBy).HasMaxLength(200).IsRequired();
        builder.HasIndex(a => a.TaskId);
        builder.HasIndex(a => a.ProjectId);
        builder.HasIndex(a => a.TenantId);
    }
}
