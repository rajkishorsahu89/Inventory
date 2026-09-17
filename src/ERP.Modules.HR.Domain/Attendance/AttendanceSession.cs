using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Attendance;

// Child of the AttendanceRecord aggregate — one row per in/out pair within a day,
// so a lunch break or an off-site trip shows up as two sessions instead of being
// silently folded into one all-day span. No TenantId of its own (matches
// PayrollItem's pattern — reachable only through its parent).
public class AttendanceSession
{
    public Guid Id { get; private set; }
    public Guid AttendanceRecordId { get; private set; }
    public DateTime CheckInAt { get; private set; }
    public DateTime? CheckOutAt { get; private set; }

    private AttendanceSession()
    {
        // EF Core
    }

    internal static AttendanceSession Create(Guid attendanceRecordId, DateTime checkInAt, DateTime? checkOutAt)
    {
        if (checkOutAt is not null && checkOutAt < checkInAt)
            throw new DomainException("Check-out time cannot be before check-in time.");

        return new AttendanceSession
        {
            Id = Guid.NewGuid(),
            AttendanceRecordId = attendanceRecordId,
            CheckInAt = checkInAt,
            CheckOutAt = checkOutAt
        };
    }

    internal void Close(DateTime checkOutAt)
    {
        if (CheckOutAt is not null)
            throw new DomainException("This session is already checked out.");

        if (checkOutAt < CheckInAt)
            throw new DomainException("Check-out time cannot be before check-in time.");

        CheckOutAt = checkOutAt;
    }
}
