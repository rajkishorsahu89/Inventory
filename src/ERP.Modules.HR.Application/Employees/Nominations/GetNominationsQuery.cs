using MediatR;

namespace ERP.Modules.HR.Application.Employees.Nominations;

public record GetNominationsQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EmployeeNominationDto>>;
