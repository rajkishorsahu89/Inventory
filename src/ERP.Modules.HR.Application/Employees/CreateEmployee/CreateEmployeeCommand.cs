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
    Guid? ManagerId,
    // When set, a login is created and an invite email sent for this employee
    // (see Employee.RequestInvite). Left null by callers that don't want a login
    // issued at all, e.g. bulk CSV import.
    string? RoleName = null) : IRequest<Guid>;
