using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Tax.Domain.TaxSlabs;

// One bracket of an org's progressive monthly income-tax structure — e.g. "income
// from 25,000 to 50,000 is taxed at 5%". Replaces the old hardcoded flat-rate
// SimplifiedTaxCalculationService: an org configures its own slabs here instead of
// a single constant baked into code. MaxIncome null means "and above" (the top,
// open-ended slab).
//
// Still a deliberate simplification, same spirit as the placeholder it replaces:
// no old-vs-new regime choice, surcharge, health & education cess, HRA exemption,
// standard deduction, or Section 80C/80D declarations — those remain future work.
public class TaxSlab : Entity
{
    public decimal MinIncome { get; private set; }
    public decimal? MaxIncome { get; private set; }
    public decimal Rate { get; private set; }

    private TaxSlab()
    {
        // EF Core
    }

    public static TaxSlab Create(Guid tenantId, decimal minIncome, decimal? maxIncome, decimal rate)
    {
        Validate(minIncome, maxIncome, rate);

        return new TaxSlab
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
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

    // Do these two income ranges (this slab's, and the given one) overlap? Used by
    // the Application-layer Create/Update handlers to reject overlapping slabs —
    // kept here as a domain-meaningful operation on the entity rather than
    // duplicated interval-math in the handler.
    public bool Overlaps(decimal minIncome, decimal? maxIncome)
    {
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
