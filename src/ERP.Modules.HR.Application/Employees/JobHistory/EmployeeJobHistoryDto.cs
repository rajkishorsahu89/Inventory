namespace ERP.Modules.HR.Application.Employees.JobHistory;

public record EmployeeJobHistoryDto(
    Guid Id,
    DateOnly EffectiveDate,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? DesignationId,
    string? DesignationName,
    Guid? ManagerId,
    string? ManagerName,
    string ChangeReason);
