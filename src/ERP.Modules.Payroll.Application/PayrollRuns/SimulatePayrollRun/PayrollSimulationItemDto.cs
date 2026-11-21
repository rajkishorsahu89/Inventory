namespace ERP.Modules.Payroll.Application.PayrollRuns.SimulatePayrollRun;

public record PayrollSimulationItemDto(
    Guid EmployeeId,
    string EmployeeName,
    decimal Gross,
    decimal PfEmployee,
    decimal EsiEmployee,
    decimal TaxDeducted,
    decimal ProfessionalTax,
    decimal LoanDeduction,
    decimal ReimbursementAmount,
    decimal BonusAmount,
    decimal LopDeduction,
    int LopDays,
    decimal GratuityAmount,
    decimal LeaveEncashmentAmount,
    decimal NetPay);
