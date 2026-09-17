using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Tax.Domain.TaxSlabs;

// One bracket of an org's progressive ANNUAL income-tax structure for a given
// financial year and regime — e.g. "in FY 2025-26 under the Old regime, income from
// 2,50,000 to 5,00,000 is taxed at 5%". MaxIncome null means "and above" (the top,
// open-ended slab).
//
// Still a deliberate simplification: no Section 80C/80D declarations beyond what
// EmployeeTaxDeclaration models — see that entity and TaxCalculationService for
// what's covered. Surcharge (with marginal relief) is modeled separately as a fixed
// catalog (SurchargeCatalog), not tenant-configurable like these slabs — it's set
// nationally by the Finance Act, not something an individual employer customizes.
public class TaxSlab : Entity
{
    public int FinancialYearStartYear { get; private set; }
    public TaxRegime Regime { get; private set; }
    public decimal MinIncome { get; private set; }
    public decimal? MaxIncome { get; private set; }
    public decimal Rate { get; private set; }

    private TaxSlab()
    {
        // EF Core
    }

    public static TaxSlab Create(Guid tenantId, int financialYearStartYear, TaxRegime regime, decimal minIncome, decimal? maxIncome, decimal rate)
    {
        Validate(minIncome, maxIncome, rate);

        return new TaxSlab
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FinancialYearStartYear = financialYearStartYear,
            Regime = regime,
            MinIncome = minIncome,
            MaxIncome = maxIncome,
            Rate = rate
        };
    }

    public void Update(decimal minIncome, decimal? maxIncome, decimal rate)
    {
        Validate(minIncome, maxIncome, rate);

        MinIncome = minIncome;
        MaxIncome = maxIncome;
        Rate = rate;
    }

    // Do these two income ranges overlap, WITHIN the same financial year and regime?
    // Slabs in different FY/regime scopes are free to overlap numerically — a New
    // Regime bracket and an Old Regime bracket both covering 5,00,000-10,00,000 is
    // expected, not a conflict.
    public bool Overlaps(int financialYearStartYear, TaxRegime regime, decimal minIncome, decimal? maxIncome)
    {
        if (FinancialYearStartYear != financialYearStartYear || Regime != regime)
            return false;

        var thisMax = MaxIncome ?? decimal.MaxValue;
        var otherMax = maxIncome ?? decimal.MaxValue;
        return minIncome < thisMax && MinIncome < otherMax;
    }

    private static void Validate(decimal minIncome, decimal? maxIncome, decimal rate)
    {
        if (minIncome < 0)
            throw new DomainException("Minimum income cannot be negative.");
        if (maxIncome is not null && maxIncome <= minIncome)
            throw new DomainException("Maximum income must be greater than minimum income.");
        if (rate is < 0 or > 1)
            throw new DomainException("Rate must be between 0 and 1 (e.g. 0.05 for 5%).");
    }
}
