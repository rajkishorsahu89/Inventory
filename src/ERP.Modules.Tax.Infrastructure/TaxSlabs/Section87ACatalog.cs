using ERP.Modules.Tax.Domain.TaxSlabs;

namespace ERP.Modules.Tax.Infrastructure.TaxSlabs;

// Section 87A rebate: employees whose taxable income does not exceed the rebate
// threshold pay no tax on their total slab liability (up to the cap). The rebate
// is a straight subtraction from the slab tax BEFORE cess and surcharge are added.
// Under the New Regime from FY 2023-24 onward the threshold and cap were raised;
// they are still allowed under New Regime despite the common misconception.
// Source: Finance Acts / CBDT circulars — not user-configurable.
public static class Section87ACatalog
{
    private record RebateRule(decimal IncomeThreshold, decimal MaxRebate);

    private static readonly IReadOnlyDictionary<(int FinancialYearStartYear, TaxRegime Regime), RebateRule> Catalog =
        new Dictionary<(int, TaxRegime), RebateRule>
        {
            [(2025, TaxRegime.Old)] = new(500_000m, 12_500m),
            [(2025, TaxRegime.New)] = new(700_000m, 25_000m),
        };

    // Returns the rebate amount (capped at MaxRebate; zero if income exceeds threshold).
    public static decimal GetRebate(decimal taxableIncome, decimal slabTaxBeforeCess, int financialYearStartYear, TaxRegime regime)
    {
        var key = (financialYearStartYear, regime);
        if (!Catalog.TryGetValue(key, out var rule))
        {
            var latestKey = Catalog.Keys
                .Where(k => k.Regime == regime)
                .OrderByDescending(k => k.FinancialYearStartYear)
                .FirstOrDefault();
            if (latestKey == default) return 0m;
            rule = Catalog[latestKey];
        }

        if (taxableIncome > rule.IncomeThreshold) return 0m;
        return Math.Min(slabTaxBeforeCess, rule.MaxRebate);
    }
}
