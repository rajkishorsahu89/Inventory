using ERP.Modules.Projects.Domain.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Projects.Infrastructure.Persistence.Configurations;

public class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.ToTable("TaskComments");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Text).HasMaxLength(5000).IsRequired();
        builder.Property(c => c.AuthorName).HasMaxLength(200).IsRequired().HasDefaultValue("");

        builder.HasIndex(c => c.TenantId);
        builder.HasIndex(c => c.TaskId);
    }
}
