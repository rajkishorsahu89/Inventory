using ERP.Modules.HR.Domain.Attendance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class AttendanceSessionConfiguration : IEntityTypeConfiguration<AttendanceSession>
{
    public void Configure(EntityTypeBuilder<AttendanceSession> builder)
    {
        builder.ToTable("AttendanceSessions", schema: "attendance");
        builder.HasKey(s => s.Id);

        // Without this, a new session added via FoldBiometricPunch to an
        // already-tracked (previously loaded, Unchanged) AttendanceRecord gets
        // misidentified as an UPDATE instead of an INSERT: EF's default Guid-key
        // convention treats any non-empty client-generated key discovered only via
        // navigation fixup as "already exists in the database." Confirmed live —
        // this produced a DbUpdateConcurrencyException ("expected to affect 1
        // row(s), but actually affected 0") on every punch that opened a new session.
        builder.Property(s => s.Id).ValueGeneratedNever();
    }
}
