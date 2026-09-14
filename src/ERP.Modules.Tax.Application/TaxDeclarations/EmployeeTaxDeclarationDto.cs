namespace ERP.Modules.Tax.Application.TaxDeclarations;

public record EmployeeTaxDeclarationDto(
    Guid Id,
    Guid EmployeeId,
    int FinancialYearStartYear,
    decimal RentPaidAnnual,
    bool IsMetroCity,
    string Status,
    DateTime SubmittedAt,
    string? RejectionReason);
