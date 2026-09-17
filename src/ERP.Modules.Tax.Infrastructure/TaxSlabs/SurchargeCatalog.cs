using ERP.Modules.Tax.Domain.TaxSlabs;

namespace ERP.Modules.Tax.Infrastructure.TaxSlabs;

// Fixed surcharge thresholds per (financial year, regime) — same "catalog, not
// tenant-configurable" spirit as StandardDeductionCatalog: surcharge is set
// nationally by the Finance Act, not something an individual employer customizes.
// Ascending-threshold arrays; TaxCalculationService picks the highest bracket a
// taxable income exceeds. Published FY 2025-26 rates. New Regime deliberately has
// no 37% bracket — Budget 2023 capped New Regime surcharge at 25%, so this can't be
// a single shared table between regimes.
public static class SurchargeCatalog
{
    private static readonly (decimal Threshold, decimal Rate)[] OldRegime2025_26 =
    [
        (5_000_000m, 0.10m),
        (10_000_000m, 0.15m),
        (20_000_000m, 0.25m),
        (50_000_000m, 0.37m),
    ];

    private static readonly (decimal Threshold, decimal Rate)[] NewRegime2025_26 =
    [
        (5_000_000m, 0.10m),
        (10_000_000m, 0.15m),
        (20_000_000m, 0.25m),
    ];

    private static readonly IReadOnlyDictionary<(int FinancialYearStartYear, TaxRegime Regime), (decimal Threshold, decimal Rate)[]> Catalog =
        new Dictionary<(int, TaxRegime), (decimal, decimal)[]>
        {
            [(2025, TaxRegime.Old)] = OldRegime2025_26,
            [(2025, TaxRegime.New)] = NewRegime2025_26,
        };

    public static (decimal Threshold, decimal Rate)[] GetFor(int financialYearStartYear, TaxRegime regime)
    {
        if (Catalog.TryGetValue((financialYearStartYear, regime), out var exact))
            return exact;

        var latestKeyForRegime = Catalog.Keys
            .Where(k => k.Regime == regime)
            .OrderByDescending(k => k.FinancialYearStartYear)
            .FirstOrDefault();

        return latestKeyForRegime == default ? [] : Catalog[latestKeyForRegime];
    }
}
