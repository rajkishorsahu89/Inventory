namespace ERP.Modules.HR.Domain.BiometricDevices;

public interface IBiometricDeviceRepository
{
    Task<BiometricDevice?> GetById(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<BiometricDevice>> GetAllForTenant(CancellationToken cancellationToken);

    // The one caller allowed to look up a device with no tenant context yet — this
    // is what DeviceAuth uses to establish one, by hashing the incoming bearer
    // token and matching it against every tenant's devices (bypasses the normal
    // tenant query filter deliberately, same rationale as PublicCareersEndpoint).
    Task<BiometricDevice?> GetByTokenHash(string tokenHash, CancellationToken cancellationToken);

    Task Add(BiometricDevice device, CancellationToken cancellationToken);
}
