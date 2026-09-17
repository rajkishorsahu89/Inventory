using ERP.Modules.HR.Domain.Attendance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords", schema: "attendance"); // §4: its own schema, distinct from "hr"
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Source).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(a => new { a.TenantId, a.EmployeeId, a.Date }).IsUnique();

        builder.Metadata.FindNavigation(nameof(AttendanceRecord.Sessions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(a => a.Sessions)
            .WithOne()
            .HasForeignKey(s => s.AttendanceRecordId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
