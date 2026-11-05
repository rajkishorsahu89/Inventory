using ERP.BuildingBlocks.Time;

namespace ERP.Api.Documents;

// Correct informational structure for Form 16 (Part A: deductor/deductee identity +
// quarter-wise TDS summary; Part B: salary/exemption/tax breakup) — not guaranteed
// to be byte-identical to the current TRACES-issued Form 16 layout or pass live
// government portal validation. A CA/compliance review is required before actual
// filing — see the compliance-exports plan's "Explicitly Deferred" section.
public record Form16PdfModel(
    string OrganisationName,
    string? OrganisationPan,
    string? OrganisationTan,
    string? OrganisationRegisteredAddress,
    string EmployeeName,
    string? EmployeePan,
    string? DesignationName,
    string EmployeeEmail,
    int FinancialYearStartYear,
    IReadOnlyList<(int Quarter, decimal TaxDeducted)> QuarterlyTds,
    decimal AnnualBasic,
    decimal AnnualHra,
    decimal AnnualSpecialAllowance,
    decimal AnnualBonusAmount,
    decimal GrossSalary,
    decimal StandardDeduction,
    decimal HraExemption,
    decimal Section80CAmount,
    decimal Section80DAmount,
    decimal TaxableIncome,
    decimal TotalTaxLiability,
    decimal TotalTaxDeposited,
    string Regime,
    decimal PriorEmployerIncome,
    decimal PriorEmployerTaxDeducted,
    decimal Surcharge,
    decimal Section80CCD2Amount = 0)
{
    public string FinancialYearDisplay => $"FY {FinancialYear.ToDisplayString(FinancialYearStartYear)}";
}
