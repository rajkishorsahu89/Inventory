namespace ERP.Modules.HR.Domain.BiometricDevices;

public interface IEmployeeDeviceMappingRepository
{
    // The reverse lookup punch ingestion needs: a device's own deviceUserId ->
    // our EmployeeId.
    Task<EmployeeDeviceMapping?> GetByDeviceAndDeviceUserId(Guid deviceId, string deviceUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<EmployeeDeviceMapping>> GetAllForDevice(Guid deviceId, CancellationToken cancellationToken);

    Task<EmployeeDeviceMapping?> GetById(Guid id, CancellationToken cancellationToken);

    Task Add(EmployeeDeviceMapping mapping, CancellationToken cancellationToken);

    Task Remove(EmployeeDeviceMapping mapping, CancellationToken cancellationToken);
}
