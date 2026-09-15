using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.MapEmployeeToDevice;

public record MapEmployeeToDeviceCommand(Guid DeviceId, Guid EmployeeId, string DeviceUserId) : IRequest<Guid>;
