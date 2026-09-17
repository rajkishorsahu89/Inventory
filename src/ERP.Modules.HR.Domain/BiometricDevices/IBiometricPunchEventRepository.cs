namespace ERP.Modules.HR.Domain.BiometricDevices;

public interface IBiometricPunchEventRepository
{
    Task Add(BiometricPunchEvent punchEvent, CancellationToken cancellationToken);

    Task<int> CountForDeviceToday(Guid deviceId, CancellationToken cancellationToken);

    // Batched once per device list, not once per device — same reasoning as every
    // other bulk lookup in this codebase (e.g. RunPayrollCommandHandler's loan/
    // claim/bonus dictionaries).
    Task<IReadOnlyDictionary<Guid, int>> CountForDevicesToday(IReadOnlyList<Guid> deviceIds, CancellationToken cancellationToken);

    // Mid-setup debugging signal: which device-user-ids are showing up on this
    // device's punches without resolving to an employee, grouped (not a raw punch
    // list) and excluding any DeviceUserId that already has a mapping now, even
    // though its historical rows were logged Mapped=false before that mapping
    // existed — see BiometricPunchEventRepository for why.
    Task<IReadOnlyList<UnmappedDeviceUserIdSummary>> GetUnmappedDeviceUserIdsForDevice(Guid deviceId, DateTime sinceUtc, CancellationToken cancellationToken);

    // Backs the punch-dedup check — a device event id is only ever meaningful
    // scoped to the device that issued it.
    Task<BiometricPunchEvent?> GetByDeviceAndEventId(Guid deviceId, string deviceEventId, CancellationToken cancellationToken);
}
