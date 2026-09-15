using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.MapEmployeeToDevice;

public class MapEmployeeToDeviceCommandHandler : IRequestHandler<MapEmployeeToDeviceCommand, Guid>
{
    private readonly IEmployeeDeviceMappingRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public MapEmployeeToDeviceCommandHandler(
        IEmployeeDeviceMappingRepository repository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(MapEmployeeToDeviceCommand request, CancellationToken cancellationToken)
    {
        if (await _repository.GetByDeviceAndDeviceUserId(request.DeviceId, request.DeviceUserId, cancellationToken) is not null)
            throw new DomainException("This device user ID is already mapped to an employee on this device.");

        var existingMappings = await _repository.GetAllForDevice(request.DeviceId, cancellationToken);
        if (existingMappings.Any(m => m.EmployeeId == request.EmployeeId))
            throw new DomainException("This employee is already mapped on this device — remove the existing mapping first.");

        var mapping = EmployeeDeviceMapping.Map(_tenantContext.TenantId, request.DeviceId, request.EmployeeId, request.DeviceUserId);

        await _repository.Add(mapping, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return mapping.Id;
    }
}
