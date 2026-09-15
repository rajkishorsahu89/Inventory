namespace ERP.Modules.HR.Domain.BiometricDevices;

public interface IBiometricPunchEventRepository
{
    Task Add(BiometricPunchEvent punchEvent, CancellationToken cancellationToken);

    Task<int> CountForDeviceToday(Guid deviceId, CancellationToken cancellationToken);

    // Batched once per device list, not once per device — same reasoning as every
    // other bulk lookup in this codebase (e.g. RunPayrollCommandHandler's loan/
    // claim/bonus dictionaries).
    Task<IReadOnlyDictionary<Guid, int>> CountForDevicesToday(IReadOnlyList<Guid> deviceIds, CancellationToken cancellationToken);
}
