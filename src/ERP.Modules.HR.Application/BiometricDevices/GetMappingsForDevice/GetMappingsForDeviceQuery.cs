using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetMappingsForDevice;

public record GetMappingsForDeviceQuery(Guid DeviceId) : IRequest<IReadOnlyList<EmployeeDeviceMappingDto>>;
