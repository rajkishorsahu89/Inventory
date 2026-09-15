using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;

public record GetAllDevicesQuery : IRequest<IReadOnlyList<BiometricDeviceDto>>;
