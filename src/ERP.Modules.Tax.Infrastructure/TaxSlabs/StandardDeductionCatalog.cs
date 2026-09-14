using ERP.Modules.Tax.Domain.TaxSlabs;

namespace ERP.Modules.Tax.Infrastructure.TaxSlabs;

// Fixed annual standard deduction per (financial year, regime) — modeled as data,
// same "catalog, not branching" spirit as DefaultSlabsCatalog, so a New Regime entry
// (a later phase) is just another dictionary row, not an if/else in the calculator.
// Old Regime FY 2025-26's published figure is Rs 50,000; New Regime isn't populated
// yet — that lands with the New Regime toggle phase.
public static class StandardDeductionCatalog
{
    private static readonly IReadOnlyDictionary<(int FinancialYearStartYear, TaxRegime Regime), decimal> Catalog =
        new Dictionary<(int, TaxRegime), decimal>
        {
            [(2025, TaxRegime.Old)] = 50_000m,
        };

    public static decimal GetFor(int financialYearStartYear, TaxRegime regime)
    {
        if (Catalog.TryGetValue((financialYearStartYear, regime), out var exact))
            return exact;

        var latestKeyForRegime = Catalog.Keys
            .Where(k => k.Regime == regime)
            .OrderByDescending(k => k.FinancialYearStartYear)
            .FirstOrDefault();

        return latestKeyForRegime == default ? 0m : Catalog[latestKeyForRegime];
    }
}
