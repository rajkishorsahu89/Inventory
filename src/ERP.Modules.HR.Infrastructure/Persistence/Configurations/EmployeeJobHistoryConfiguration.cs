using ERP.Modules.HR.Domain.JobHistory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class EmployeeJobHistoryConfiguration : IEntityTypeConfiguration<EmployeeJobHistory>
{
    public void Configure(EntityTypeBuilder<EmployeeJobHistory> builder)
    {
        builder.ToTable("EmployeeJobHistory");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.ChangeReason).HasMaxLength(200).IsRequired();

        builder.HasIndex(h => new { h.EmployeeId, h.EffectiveDate });
    }
}
