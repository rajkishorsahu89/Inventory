using MediatR;

namespace ERP.Modules.HR.Application.Departments.CreateDepartment;

public record CreateDepartmentCommand(string Name) : IRequest<Guid>;
