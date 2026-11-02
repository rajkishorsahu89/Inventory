namespace ERP.Modules.Payroll.Application.Lop;

public record LopEntryDto(
    Guid Id,
    Guid EmployeeId,
    int Month,
    int Year,
    decimal LopDays,
    string? Reason,
    DateTime CreatedAt);
