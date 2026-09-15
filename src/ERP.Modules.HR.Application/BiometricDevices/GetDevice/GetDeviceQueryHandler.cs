using ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetDevice;

public class GetDeviceQueryHandler : IRequestHandler<GetDeviceQuery, BiometricDeviceDto?>
{
    private readonly IBiometricDeviceRepository _repository;

    public GetDeviceQueryHandler(IBiometricDeviceRepository repository)
    {
        _repository = repository;
    }

    public async Task<BiometricDeviceDto?> Handle(GetDeviceQuery request, CancellationToken cancellationToken)
    {
        var device = await _repository.GetById(request.Id, cancellationToken);
        return device is null
            ? null
            : new BiometricDeviceDto(device.Id, device.Label, device.BranchId, device.Provider, device.SyncMode, device.IsEnabled, device.LastSyncedAt);
    }
}
