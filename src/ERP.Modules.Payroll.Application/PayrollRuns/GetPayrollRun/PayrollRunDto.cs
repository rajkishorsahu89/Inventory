namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public record PayrollRunDto(
    Guid Id,
    int PayPeriodMonth,
    int PayPeriodYear,
    string Status,
    string RunType,
    string? Reason,
    DateTime RunDate,
    Guid RunByUserId,
    Guid? ApprovedByUserId,
    DateTime? ApprovedAt,
    bool IsLocked,
    DateTime? LockedAt,
    IReadOnlyList<PayrollItemDto> Items);
