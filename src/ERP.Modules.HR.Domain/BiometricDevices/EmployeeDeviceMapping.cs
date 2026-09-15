using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.BiometricDevices;

// A small lookup table pairing a device's own internal user ID (however that
// vendor identifies an enrolled fingerprint/face — a badge number, an internal
// numeric ID, etc.) to our Employee — no effective-dating/history, unlike
// EmployeePfProfile/EmployeeEsiProfile: re-mapping just replaces the value.
// One employee can be mapped across multiple devices (main gate + a branch
// office), but only once per device (enforced by the unique indexes in
// EmployeeDeviceMappingConfiguration).
public class EmployeeDeviceMapping : Entity
{
    public Guid DeviceId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string DeviceUserId { get; private set; } = null!;

    private EmployeeDeviceMapping()
    {
        // EF Core
    }

    public static EmployeeDeviceMapping Map(Guid tenantId, Guid deviceId, Guid employeeId, string deviceUserId)
    {
        if (string.IsNullOrWhiteSpace(deviceUserId))
            throw new DomainException("Device user ID is required.");

        return new EmployeeDeviceMapping
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            DeviceId = deviceId,
            EmployeeId = employeeId,
            DeviceUserId = deviceUserId
        };
    }
}
