using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.RegisterDevice;

public class RegisterDeviceCommandHandler : IRequestHandler<RegisterDeviceCommand, RegisterDeviceResult>
{
    private readonly IBiometricDeviceRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterDeviceCommandHandler(
        IBiometricDeviceRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<RegisterDeviceResult> Handle(RegisterDeviceCommand request, CancellationToken cancellationToken)
    {
        var (device, rawToken) = BiometricDevice.Register(
            _tenantContext.TenantId, request.Label, request.BranchId, request.Provider, request.SyncMode);

        await _repository.Add(device, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisterDeviceResult(device.Id, rawToken);
    }
}
