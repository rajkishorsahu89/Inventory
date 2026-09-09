namespace ERP.Modules.HR.Application.Employees;

public record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    DateOnly DateOfJoining,
    string Status);
