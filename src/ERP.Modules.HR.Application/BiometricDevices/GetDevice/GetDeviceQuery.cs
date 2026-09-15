using ERP.Modules.HR.Application.BiometricDevices.GetAllDevices;
using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.GetDevice;

public record GetDeviceQuery(Guid Id) : IRequest<BiometricDeviceDto?>;
