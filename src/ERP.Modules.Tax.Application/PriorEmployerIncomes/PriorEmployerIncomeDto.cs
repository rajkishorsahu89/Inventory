namespace ERP.Modules.Tax.Application.PriorEmployerIncomes;

public record PriorEmployerIncomeDto(
    Guid Id,
    Guid EmployeeId,
    int FinancialYearStartYear,
    string EmployerName,
    decimal IncomeEarned,
    decimal TaxDeducted,
    string Status,
    DateTime SubmittedAt,
    string? RejectionReason);
