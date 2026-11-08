using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class LeaveEncashmentRequestConfiguration : IEntityTypeConfiguration<LeaveEncashmentRequest>
{
    public void Configure(EntityTypeBuilder<LeaveEncashmentRequest> builder)
    {
        builder.ToTable("LeaveEncashmentRequest");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.LeaveType).HasMaxLength(50);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(r => r.EmployeeId);
    }
}
