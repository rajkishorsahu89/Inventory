using MediatR;

namespace ERP.Modules.HR.Application.Departments.DeleteDepartment;

public record DeleteDepartmentCommand(Guid DepartmentId) : IRequest;
