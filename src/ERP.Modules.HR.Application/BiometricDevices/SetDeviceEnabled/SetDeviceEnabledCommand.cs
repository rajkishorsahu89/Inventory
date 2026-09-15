using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.SetDeviceEnabled;

public record SetDeviceEnabledCommand(Guid Id, bool Enabled) : IRequest;
