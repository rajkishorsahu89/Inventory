namespace ERP.Modules.Payroll.Application.Payslips;

public record PayslipSummaryDto(
    Guid PayrollRunId,
    int PayPeriodMonth,
    int PayPeriodYear,
    DateTime RunDate,
    decimal NetPay);
