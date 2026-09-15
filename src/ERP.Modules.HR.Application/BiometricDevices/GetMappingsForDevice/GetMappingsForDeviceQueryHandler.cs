using ERP.Modules.HR.Domain.BiometricDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetMappingsForDevice;

public class GetMappingsForDeviceQueryHandler : IRequestHandler<GetMappingsForDeviceQuery, IReadOnlyList<EmployeeDeviceMappingDto>>
{
    private readonly IEmployeeDeviceMappingRepository _repository;

    public GetMappingsForDeviceQueryHandler(IEmployeeDeviceMappingRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<EmployeeDeviceMappingDto>> Handle(GetMappingsForDeviceQuery request, CancellationToken cancellationToken)
    {
        var mappings = await _repository.GetAllForDevice(request.DeviceId, cancellationToken);
        return mappings.Select(m => new EmployeeDeviceMappingDto(m.Id, m.EmployeeId, m.DeviceUserId)).ToList();
    }
}
