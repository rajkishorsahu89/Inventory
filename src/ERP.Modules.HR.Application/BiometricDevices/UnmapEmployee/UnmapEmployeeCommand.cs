using MediatR;

namespace ERP.Modules.HR.Application.BiometricDevices.UnmapEmployee;

public record UnmapEmployeeCommand(Guid MappingId) : IRequest;
