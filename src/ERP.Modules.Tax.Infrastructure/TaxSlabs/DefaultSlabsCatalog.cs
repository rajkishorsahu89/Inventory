using ERP.Modules.Tax.Domain.TaxSlabs;

namespace ERP.Modules.Tax.Infrastructure.TaxSlabs;

// Fallback ANNUAL slab tables used when a tenant hasn't configured its own TaxSlab
// rows for a given (financial year, regime) — same placeholder spirit as before,
// applied per FY/regime instead of being the single, only option. Seeded with the
// published FY 2025-26 tables; TaxCalculationService falls back to the latest seeded
// FY's table for the requested regime if an exact FY match isn't found.
public static class DefaultSlabsCatalog
{
    private static readonly (decimal Min, decimal? Max, decimal Rate)[] OldRegime2025_26 =
    [
        (0m, 250_000m, 0m),
        (250_000m, 500_000m, 0.05m),
        (500_000m, 1_000_000m, 0.20m),
        (1_000_000m, null, 0.30m)
    ];

    private static readonly (decimal Min, decimal? Max, decimal Rate)[] NewRegime2025_26 =
    [
        (0m, 300_000m, 0m),
        (300_000m, 700_000m, 0.05m),
        (700_000m, 1_000_000m, 0.10m),
        (1_000_000m, 1_200_000m, 0.15m),
        (1_200_000m, 1_500_000m, 0.20m),
        (1_500_000m, null, 0.30m)
    ];

    private static readonly IReadOnlyDictionary<(int FinancialYearStartYear, TaxRegime Regime), (decimal Min, decimal? Max, decimal Rate)[]> Catalog =
        new Dictionary<(int, TaxRegime), (decimal, decimal?, decimal)[]>
        {
            [(2025, TaxRegime.Old)] = OldRegime2025_26,
            [(2025, TaxRegime.New)] = NewRegime2025_26,
        };

    public static (decimal Min, decimal? Max, decimal Rate)[] GetFor(int financialYearStartYear, TaxRegime regime)
    {
        if (Catalog.TryGetValue((financialYearStartYear, regime), out var exact))
            return exact;

        // No exact FY match seeded — fall back to the latest seeded FY for the same
        // regime rather than silently crossing to the other regime's table.
        var latestKeyForRegime = Catalog.Keys
            .Where(k => k.Regime == regime)
            .OrderByDescending(k => k.FinancialYearStartYear)
            .First();

        return Catalog[latestKeyForRegime];
    }
}
