namespace ERP.Modules.HR.Application.Employees.Dependents;

public record EmployeeDependentDto(
    Guid Id,
    string Name,
    string Relationship,
    DateOnly? DateOfBirth,
    string? Gender);
