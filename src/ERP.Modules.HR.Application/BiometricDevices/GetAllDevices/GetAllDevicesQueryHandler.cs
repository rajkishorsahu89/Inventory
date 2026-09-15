using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;

public class GetAllDevicesQueryHandler : IRequestHandler<GetAllDevicesQuery, IReadOnlyList<BiometricDeviceDto>>
{
    private readonly IBiometricDeviceRepository _repository;
    private readonly IBiometricPunchEventRepository _punchEventRepository;

    public GetAllDevicesQueryHandler(IBiometricDeviceRepository repository, IBiometricPunchEventRepository punchEventRepository)
    {
        _repository = repository;
        _punchEventRepository = punchEventRepository;
    }

    public async Task<IReadOnlyList<BiometricDeviceDto>> Handle(GetAllDevicesQuery request, CancellationToken cancellationToken)
    {
        var devices = await _repository.GetAllForTenant(cancellationToken);
        var punchCounts = await _punchEventRepository.CountForDevicesToday(devices.Select(d => d.Id).ToList(), cancellationToken);
        var now = DateTime.UtcNow;

        return devices
            .Select(d => new BiometricDeviceDto(
                d.Id, d.Label, d.BranchId, d.Provider, d.SyncMode, d.IsEnabled, d.LastSyncedAt,
                punchCounts.GetValueOrDefault(d.Id), d.IsStale(now), d.VendorApiCredentialProtected is not null))
            .ToList();
    }
}
