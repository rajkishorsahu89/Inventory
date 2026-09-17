using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Application.ProfessionalTaxCalculation;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;

namespace ERP.Modules.Tax.Infrastructure;

// No annualization, YTD, or regime — Professional Tax is a flat monthly amount
// banded by this month's gross wage, same "check-this-month's-wage" shape as
// EsiCalculationService, not TaxCalculationService's TDS machinery.
public class ProfessionalTaxCalculationService : IProfessionalTaxCalculationService
{
    private readonly IProfessionalTaxSlabRepository _repository;
    private readonly ITenantContext _tenantContext;

    public ProfessionalTaxCalculationService(IProfessionalTaxSlabRepository repository, ITenantContext tenantContext)
    {
        _repository = repository;
        _tenantContext = tenantContext;
    }

    public async Task<ProfessionalTaxResult> Calculate(Guid employeeId, string? state, decimal grossWage, CancellationToken cancellationToken)
    {
        // No state set, or no slabs configured for it yet — zero-safe default,
        // same as ESI's "no profile" case, not an error.
        if (string.IsNullOrWhiteSpace(state))
            return new ProfessionalTaxResult(0);

        var slabs = await _repository.GetForTenant(_tenantContext.TenantId, state, cancellationToken);
        var band = slabs
            .Where(s => grossWage >= s.MinIncome && (s.MaxIncome is null || grossWage <= s.MaxIncome))
            .OrderByDescending(s => s.MinIncome)
            .FirstOrDefault();

        return new ProfessionalTaxResult(band?.Amount ?? 0);
    }
}
