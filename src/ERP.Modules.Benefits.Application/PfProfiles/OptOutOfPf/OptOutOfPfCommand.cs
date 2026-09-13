using MediatR;

namespace ERP.Modules.Benefits.Application.PfProfiles.OptOutOfPf;

public record OptOutOfPfCommand(Guid EmployeeId) : IRequest;
