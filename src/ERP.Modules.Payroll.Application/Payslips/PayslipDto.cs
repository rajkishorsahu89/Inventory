namespace ERP.Modules.Payroll.Application.Payslips;

public record PayslipDto(
    Guid PayrollRunId,
    int PayPeriodMonth,
    int PayPeriodYear,
    string RunStatus,
    string RunType,
    DateTime RunDate,
    decimal Basic,
    decimal Hra,
    decimal SpecialAllowance,
    decimal GrossPay,
    decimal PfEmployeeContribution,
    decimal PfEmployerContribution,
    decimal PensionContribution,
    decimal EsiEmployeeDeduction,
    decimal EsiEmployerContribution,
    decimal TaxDeducted,
    decimal ProfessionalTaxDeducted,
    decimal LoanDeduction,
    decimal ReimbursementAmount,
    decimal BonusAmount,
    decimal NetPay);
