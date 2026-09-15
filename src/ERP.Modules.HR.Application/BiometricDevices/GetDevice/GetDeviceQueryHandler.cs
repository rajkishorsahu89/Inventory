using ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetDevice;

public class GetDeviceQueryHandler : IRequestHandler<GetDeviceQuery, BiometricDeviceDto?>
{
    private readonly IBiometricDeviceRepository _repository;
    private readonly IBiometricPunchEventRepository _punchEventRepository;

    public GetDeviceQueryHandler(IBiometricDeviceRepository repository, IBiometricPunchEventRepository punchEventRepository)
    {
        _repository = repository;
        _punchEventRepository = punchEventRepository;
    }

    public async Task<BiometricDeviceDto?> Handle(GetDeviceQuery request, CancellationToken cancellationToken)
    {
        var device = await _repository.GetById(request.Id, cancellationToken);
        if (device is null)
            return null;

        var punchCountToday = await _punchEventRepository.CountForDeviceToday(device.Id, cancellationToken);
        return new BiometricDeviceDto(
            device.Id, device.Label, device.BranchId, device.Provider, device.SyncMode, device.IsEnabled,
            device.LastSyncedAt, punchCountToday, device.IsStale(DateTime.UtcNow), device.VendorApiCredentialProtected is not null);
    }
}
