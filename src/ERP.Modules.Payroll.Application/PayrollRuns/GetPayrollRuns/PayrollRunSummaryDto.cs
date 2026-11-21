namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRuns;

public record PayrollRunSummaryDto(
    Guid Id,
    int PayPeriodMonth,
    int PayPeriodYear,
    string Status,
    string RunType,
    DateTime RunDate,
    int EmployeeCount,
    decimal TotalNetPay,
    bool IsLocked = false);
