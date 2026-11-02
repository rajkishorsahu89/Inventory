namespace ERP.Modules.Payroll.Application.Loans.GetLoanRepaymentSchedule;

public record LoanRepaymentScheduleItemDto(
    int InstallmentNumber,
    DateOnly DueDate,
    decimal EmiAmount,
    decimal PrincipalComponent,
    decimal OutstandingAfter,
    string Status,
    DateOnly? PaidOn,
    Guid? PayrollRunId);
