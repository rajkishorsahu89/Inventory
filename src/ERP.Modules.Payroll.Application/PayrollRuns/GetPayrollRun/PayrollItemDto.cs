namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public record PayrollItemDto(
    Guid Id,
    Guid EmployeeId,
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
    Guid? LoanId,
    decimal ReimbursementAmount,
    decimal BonusAmount,
    decimal GratuityAmount,
    decimal LeaveEncashmentAmount,
    decimal NetPay);
