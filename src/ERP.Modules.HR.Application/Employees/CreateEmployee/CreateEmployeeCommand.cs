using MediatR;

namespace ERP.Modules.HR.Application.Employees.CreateEmployee;

public record CreateEmployeeCommand(
    string FirstName,
    string LastName,
    string Email,
    DateOnly DateOfJoining,
    Guid? DepartmentId,
    Guid? DesignationId,
    Guid? BranchId,
    Guid? ManagerId) : IRequest<Guid>;
