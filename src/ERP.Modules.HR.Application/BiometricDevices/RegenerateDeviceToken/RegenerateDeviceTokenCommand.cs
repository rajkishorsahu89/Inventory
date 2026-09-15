using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.RegenerateDeviceToken;

public record RegenerateDeviceTokenCommand(Guid Id) : IRequest<string>;
