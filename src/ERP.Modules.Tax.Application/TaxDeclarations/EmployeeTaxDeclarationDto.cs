namespace ERP.Modules.Tax.Application.TaxDeclarations;

public record EmployeeTaxDeclarationDto(
    Guid Id,
    Guid EmployeeId,
    int FinancialYearStartYear,
    decimal RentPaidAnnual,
    bool IsMetroCity,
    decimal Section80CAmount,
    decimal Section80DSelfAndFamily,
    decimal Section80DParents,
    string Regime,
    string Status,
    DateTime SubmittedAt,
    string? RejectionReason);
