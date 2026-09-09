namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public record PayrollRunDto(
    Guid Id,
    int PayPeriodMonth,
    int PayPeriodYear,
    string Status,
    DateTime RunDate,
    IReadOnlyList<PayrollItemDto> Items);
