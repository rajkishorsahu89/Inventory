namespace ERP.Modules.HR.Application.Employees.GetEmployees;

public record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    DateOnly DateOfJoining,
    string Status);
