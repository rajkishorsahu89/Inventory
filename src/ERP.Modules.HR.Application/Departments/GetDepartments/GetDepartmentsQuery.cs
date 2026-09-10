using MediatR;

namespace ERP.Modules.HR.Application.Departments.GetDepartments;

public record GetDepartmentsQuery : IRequest<IReadOnlyList<DepartmentDto>>;
