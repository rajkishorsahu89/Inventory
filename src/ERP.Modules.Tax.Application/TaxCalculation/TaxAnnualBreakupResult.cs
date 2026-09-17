namespace ERP.Modules.Tax.Application.TaxCalculation;

// Form 16 Part B's exact breakup — the same exemption/deduction math Calculate
// already applies every month, exposed here as a finished-year summary so what
// Form 16 prints is provably the same figures actually used to withhold TDS all
// year, not a re-implementation that can drift.
public record TaxAnnualBreakupResult(
    decimal GrossSalary,
    decimal StandardDeduction,
    decimal HraExemption,
    decimal Section80CAmount,
    decimal Section80DAmount,
    decimal TaxableIncome,
    decimal TotalTaxLiability,
    string Regime,
    decimal PriorEmployerIncome,
    decimal PriorEmployerTaxDeducted,
    decimal Surcharge);
