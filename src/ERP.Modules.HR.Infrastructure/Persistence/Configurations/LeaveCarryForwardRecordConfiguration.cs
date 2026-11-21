using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class LeaveCarryForwardRecordConfiguration : IEntityTypeConfiguration<LeaveCarryForwardRecord>
{
    public void Configure(EntityTypeBuilder<LeaveCarryForwardRecord> builder)
    {
        builder.ToTable("LeaveCarryForwardRecords", "hr");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.LeaveType).HasMaxLength(50).IsRequired();
        builder.HasIndex(r => new { r.TenantId, r.EmployeeId, r.Year, r.LeaveType }).IsUnique();
    }
}
