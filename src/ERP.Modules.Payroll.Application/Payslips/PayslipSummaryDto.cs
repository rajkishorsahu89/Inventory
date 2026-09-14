namespace ERP.Modules.Payroll.Application.Payslips;

public record PayslipSummaryDto(
    Guid PayrollRunId,
    int PayPeriodMonth,
    int PayPeriodYear,
    string RunStatus,
    string RunType,
    DateTime RunDate,
    decimal NetPay);
