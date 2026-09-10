using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Attendance;

public class AttendanceRecord : Entity
{
    public Guid EmployeeId { get; private set; }
    public DateOnly Date { get; private set; }
    public DateTime CheckInAt { get; private set; }
    public DateTime? CheckOutAt { get; private set; }
    public AttendanceSource Source { get; private set; }

    private AttendanceRecord()
    {
        // EF Core
    }

    public static AttendanceRecord CheckIn(Guid tenantId, Guid employeeId, DateOnly date, AttendanceSource source)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Date = date,
            CheckInAt = DateTime.UtcNow,
            Source = source
        };

    // An admin backfilling a day someone forgot to check in for at all — as
    // opposed to CheckIn, which always stamps "now", this takes explicit times so
    // a past day can be entered after the fact.
    public static AttendanceRecord CreateManual(
        Guid tenantId, Guid employeeId, DateOnly date, DateTime checkInAt, DateTime? checkOutAt, AttendanceSource source)
    {
        if (checkOutAt is not null && checkOutAt < checkInAt)
            throw new DomainException("Check-out time cannot be before check-in time.");

        return new AttendanceRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Date = date,
            CheckInAt = checkInAt,
            CheckOutAt = checkOutAt,
            Source = source
        };
    }

    public void CheckOut()
    {
        if (CheckOutAt is not null)
            throw new DomainException("This attendance record is already checked out.");

        CheckOutAt = DateTime.UtcNow;
    }

    // An admin correcting an existing record's times — e.g. someone checked in but
    // the system recorded the wrong time, or they forgot to check out and the
    // record needs a real check-out time filled in after the fact.
    public void Regularize(DateTime checkInAt, DateTime? checkOutAt)
    {
        if (checkOutAt is not null && checkOutAt < checkInAt)
            throw new DomainException("Check-out time cannot be before check-in time.");

        CheckInAt = checkInAt;
        CheckOutAt = checkOutAt;
    }
}
