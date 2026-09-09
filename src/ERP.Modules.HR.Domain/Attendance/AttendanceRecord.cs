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

    public void CheckOut()
    {
        if (CheckOutAt is not null)
            throw new DomainException("This attendance record is already checked out.");

        CheckOutAt = DateTime.UtcNow;
    }
}
