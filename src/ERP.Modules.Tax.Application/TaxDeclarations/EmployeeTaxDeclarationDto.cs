namespace ERP.Modules.Tax.Application.TaxDeclarations;

public record EmployeeTaxDeclarationDto(
    Guid Id,
    Guid EmployeeId,
    int FinancialYearStartYear,
    decimal RentPaidAnnual,
    bool IsMetroCity,
    decimal PpfAmount,
    decimal ElssAmount,
    decimal LifeInsurancePremiumAmount,
    decimal HomeLoanPrincipalAmount,
    decimal TuitionFeesAmount,
    decimal OtherSection80CAmount,
    decimal Section80DSelfAndFamily,
    decimal Section80DParents,
    string Regime,
    string Status,
    DateTime SubmittedAt,
    string? RejectionReason)
{
    private const decimal Section80CCap = 150_000m;

    // Mirrors EmployeeTaxDeclaration.Section80CAmount exactly — the capped
    // deduction, computed here (not on the server query) since this record is a
    // plain DTO, same pattern as Form16PdfModel.FinancialYearDisplay.
    public decimal Section80CAmount => Math.Min(
        PpfAmount + ElssAmount + LifeInsurancePremiumAmount + HomeLoanPrincipalAmount + TuitionFeesAmount + OtherSection80CAmount,
        Section80CCap);
}
