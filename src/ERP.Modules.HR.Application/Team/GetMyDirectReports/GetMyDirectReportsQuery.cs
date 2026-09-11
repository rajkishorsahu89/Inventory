using ERP.Modules.HR.Application.Employees;
using MediatR;

namespace ERP.Modules.HR.Application.Team.GetMyDirectReports;

public record GetMyDirectReportsQuery : IRequest<IReadOnlyList<EmployeeDto>>;
