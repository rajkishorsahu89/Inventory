using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;

public class GetAllDevicesQueryHandler : IRequestHandler<GetAllDevicesQuery, IReadOnlyList<BiometricDeviceDto>>
{
    private readonly IBiometricDeviceRepository _repository;

    public GetAllDevicesQueryHandler(IBiometricDeviceRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<BiometricDeviceDto>> Handle(GetAllDevicesQuery request, CancellationToken cancellationToken)
    {
        var devices = await _repository.GetAllForTenant(cancellationToken);

        return devices
            .Select(d => new BiometricDeviceDto(d.Id, d.Label, d.BranchId, d.Provider, d.SyncMode, d.IsEnabled, d.LastSyncedAt))
            .ToList();
    }
}
