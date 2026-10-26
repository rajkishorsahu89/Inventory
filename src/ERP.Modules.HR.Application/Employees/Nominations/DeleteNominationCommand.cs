using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public record DeleteNominationCommand(Guid NominationId) : IRequest;
