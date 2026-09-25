using MediatR;

namespace ERP.Modules.HR.Application.EmployeeCases.GetMyGrievances;

public record GetMyGrievancesQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EmployeeCaseDto>>;
