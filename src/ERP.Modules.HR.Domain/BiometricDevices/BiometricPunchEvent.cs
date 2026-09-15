using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.BiometricDevices;

// A raw record of every punch a device sends us, logged independent of whether it
// resolved to an employee or touched an AttendanceRecord. This is what makes
// "last synced" / "punch count today" queryable without needing AttendanceRecord
// to know which physical device produced it (it correctly doesn't), and gives an
// admin mid-setup a real signal ("the device is reaching us") even before any
// employee mapping exists.
public class BiometricPunchEvent : Entity
{
    public Guid DeviceId { get; private set; }
    public string DeviceUserId { get; private set; } = null!;
    public DateTime PunchAt { get; private set; }
    public DateTime ReceivedAt { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public bool Mapped { get; private set; }

    private BiometricPunchEvent()
    {
        // EF Core
    }

    public static BiometricPunchEvent Record(Guid tenantId, Guid deviceId, string deviceUserId, DateTime punchAt, Guid? employeeId)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            DeviceId = deviceId,
            DeviceUserId = deviceUserId,
            PunchAt = punchAt,
            ReceivedAt = DateTime.UtcNow,
            EmployeeId = employeeId,
            Mapped = employeeId is not null
        };
}
