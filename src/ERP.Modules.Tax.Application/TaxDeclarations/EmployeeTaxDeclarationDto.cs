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
    string? RejectionReason,
    decimal HomeLoanInterestAmount = 0,
    decimal NpsContributionAmount = 0,
    decimal EducationLoanInterestAmount = 0,
    decimal Donation80GAmount = 0)
{
    private const decimal Section80CCap = 150_000m;
    private const decimal Section24BCap = 200_000m;
    private const decimal Section80CCD1BCap = 50_000m;

    public decimal Section80CAmount => Math.Min(
        PpfAmount + ElssAmount + LifeInsurancePremiumAmount + HomeLoanPrincipalAmount + TuitionFeesAmount + OtherSection80CAmount,
        Section80CCap);

    public decimal Section24BDeduction => Math.Min(HomeLoanInterestAmount, Section24BCap);
    public decimal Section80CCD1BDeduction => Math.Min(NpsContributionAmount, Section80CCD1BCap);
    public decimal Section80GDeduction => Donation80GAmount * 0.5m;
}
