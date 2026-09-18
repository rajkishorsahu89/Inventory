namespace ERP.Modules.HR.Application.Employees.ImportEmployees;

public record ImportEmployeeRow(
    string FirstName, string LastName, string Email, DateOnly DateOfJoining,
    string? DepartmentName, string? DesignationName, string? BranchName);
