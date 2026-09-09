namespace ERP.Modules.Payroll.Application.PayrollRuns.GetPayrollRun;

public record PayrollItemDto(
    Guid Id,
    Guid EmployeeId,
    decimal GrossPay,
    decimal PfEmployeeContribution,
    decimal PfEmployerContribution,
    decimal PensionContribution,
    decimal TaxDeducted,
    decimal NetPay);
