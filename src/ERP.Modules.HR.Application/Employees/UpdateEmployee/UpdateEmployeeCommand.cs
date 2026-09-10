using MediatR;

namespace ERP.Modules.HR.Application.Employees.UpdateEmployee;

public record UpdateEmployeeCommand(
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    DateOnly DateOfJoining,
    Guid? DepartmentId,
    Guid? DesignationId,
    Guid? BranchId,
    Guid? ManagerId) : IRequest;
