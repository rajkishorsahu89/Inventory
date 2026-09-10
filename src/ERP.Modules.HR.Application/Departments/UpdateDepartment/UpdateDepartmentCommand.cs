using MediatR;

namespace ERP.Modules.HR.Application.Departments.UpdateDepartment;

public record UpdateDepartmentCommand(Guid DepartmentId, string Name) : IRequest;
