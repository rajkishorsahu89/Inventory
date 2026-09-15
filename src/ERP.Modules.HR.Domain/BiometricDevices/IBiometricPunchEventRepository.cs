namespace ERP.Modules.HR.Domain.BiometricDevices;

public interface IBiometricPunchEventRepository
{
    Task Add(BiometricPunchEvent punchEvent, CancellationToken cancellationToken);

    Task<int> CountForDeviceToday(Guid deviceId, CancellationToken cancellationToken);
}
