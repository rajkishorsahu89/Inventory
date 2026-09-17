using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;

// One bracket of a state's monthly Professional Tax structure — e.g. "in
// Karnataka, gross income from 15,000 and above is taxed at a flat 200/month".
// Unlike TaxSlab (income tax), there's no financial year or regime — PT is a flat
// per-month amount, not an annual, projected, regime-dependent calculation.
// MaxIncome null means "and above" (the top, open-ended slab).
//
// Tenant-editable, not a fixed built-in catalog — an employer sets up their own
// state's slabs, same reasoning TaxSlab already uses for income tax (avoids
// shipping potentially-stale "official" state figures as authoritative).
public class ProfessionalTaxSlab : Entity
{
    public string State { get; private set; } = null!;
    public decimal MinIncome { get; private set; }
    public decimal? MaxIncome { get; private set; }
    public decimal Amount { get; private set; }

    private ProfessionalTaxSlab()
    {
        // EF Core
    }

    public static ProfessionalTaxSlab Create(Guid tenantId, string state, decimal minIncome, decimal? maxIncome, decimal amount)
    {
        if (string.IsNullOrWhiteSpace(state))
            throw new DomainException("State is required.");

        Validate(minIncome, maxIncome, amount);

        return new ProfessionalTaxSlab
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            State = state,
            MinIncome = minIncome,
            MaxIncome = maxIncome,
            Amount = amount
        };
    }

    public void Update(decimal minIncome, decimal? maxIncome, decimal amount)
    {
        Validate(minIncome, maxIncome, amount);

        MinIncome = minIncome;
        MaxIncome = maxIncome;
        Amount = amount;
    }

    // Do these two income ranges overlap, WITHIN the same state? Slabs in
    // different states are free to overlap numerically.
    public bool Overlaps(string state, decimal minIncome, decimal? maxIncome)
    {
        if (!string.Equals(State, state, StringComparison.OrdinalIgnoreCase))
            return false;

        var thisMax = MaxIncome ?? decimal.MaxValue;
        var otherMax = maxIncome ?? decimal.MaxValue;
        return minIncome < thisMax && MinIncome < otherMax;
    }

    private static void Validate(decimal minIncome, decimal? maxIncome, decimal amount)
    {
        if (minIncome < 0)
            throw new DomainException("Minimum income cannot be negative.");
        if (maxIncome is not null && maxIncome <= minIncome)
            throw new DomainException("Maximum income must be greater than minimum income.");
        if (amount < 0)
            throw new DomainException("Amount cannot be negative.");
    }
}
