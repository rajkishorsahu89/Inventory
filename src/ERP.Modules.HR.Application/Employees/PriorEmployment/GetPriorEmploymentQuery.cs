using MediatR;

namespace ERP.Modules.HR.Application.Employees.PriorEmployment;

public record GetPriorEmploymentQuery(Guid EmployeeId) : IRequest<IReadOnlyList<PriorEmploymentDto>>;
