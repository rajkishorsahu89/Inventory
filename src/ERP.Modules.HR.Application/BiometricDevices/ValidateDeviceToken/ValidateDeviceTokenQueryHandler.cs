using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.ValidateDeviceToken;

public class ValidateDeviceTokenQueryHandler : IRequestHandler<ValidateDeviceTokenQuery, DeviceIdentityDto?>
{
    private readonly IBiometricDeviceRepository _repository;

    public ValidateDeviceTokenQueryHandler(IBiometricDeviceRepository repository)
    {
        _repository = repository;
    }

    public async Task<DeviceIdentityDto?> Handle(ValidateDeviceTokenQuery request, CancellationToken cancellationToken)
    {
        var device = await _repository.GetByTokenHash(request.TokenHash, cancellationToken);
        return device is null ? null : new DeviceIdentityDto(device.Id, device.TenantId, device.IsEnabled);
    }
}
