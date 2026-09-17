using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using ERP.Modules.Tax.Infrastructure;
using Xunit;

namespace ERP.Modules.Tax.Tests;

public class ProfessionalTaxCalculationServiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private const string State = "Karnataka";

    private class FakeTenantContext : ITenantContext
    {
        public Guid TenantId => ProfessionalTaxCalculationServiceTests.TenantId;
    }

    // Minimal in-memory fake — mirrors TaxCalculationServiceTests' FakeTaxSlabRepository.
    private class FakeProfessionalTaxSlabRepository : IProfessionalTaxSlabRepository
    {
        private readonly List<ProfessionalTaxSlab> _slabs = new();

        public FakeProfessionalTaxSlabRepository(params ProfessionalTaxSlab[] slabs) => _slabs.AddRange(slabs);

        public Task<ProfessionalTaxSlab?> GetById(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_slabs.SingleOrDefault(s => s.Id == id));

        public Task<IReadOnlyList<ProfessionalTaxSlab>> GetForTenant(Guid tenantId, string state, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ProfessionalTaxSlab>>(
                _slabs.Where(s => s.TenantId == tenantId && s.State == state).ToList());

        public Task Add(ProfessionalTaxSlab slab, CancellationToken cancellationToken)
        {
            _slabs.Add(slab);
            return Task.CompletedTask;
        }

        public Task Remove(ProfessionalTaxSlab slab, CancellationToken cancellationToken)
        {
            _slabs.Remove(slab);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Calculate_WithNoStateSet_ReturnsZero()
    {
        var service = new ProfessionalTaxCalculationService(new FakeProfessionalTaxSlabRepository(), new FakeTenantContext());

        var result = await service.Calculate(Guid.NewGuid(), state: null, grossWage: 20000m, CancellationToken.None);

        Assert.Equal(0m, result.Amount);
    }

    [Fact]
    public async Task Calculate_WithNoMatchingSlabForState_ReturnsZero()
    {
        var service = new ProfessionalTaxCalculationService(new FakeProfessionalTaxSlabRepository(), new FakeTenantContext());

        var result = await service.Calculate(Guid.NewGuid(), "Maharashtra", grossWage: 20000m, CancellationToken.None);

        Assert.Equal(0m, result.Amount);
    }

    [Fact]
    public async Task Calculate_BelowSlabThreshold_ReturnsZero()
    {
        var repository = new FakeProfessionalTaxSlabRepository(
            ProfessionalTaxSlab.Create(TenantId, State, 0m, 14999m, 0m),
            ProfessionalTaxSlab.Create(TenantId, State, 15000m, null, 200m));
        var service = new ProfessionalTaxCalculationService(repository, new FakeTenantContext());

        var result = await service.Calculate(Guid.NewGuid(), State, grossWage: 10000m, CancellationToken.None);

        Assert.Equal(0m, result.Amount);
    }

    [Fact]
    public async Task Calculate_AboveSlabThreshold_ReturnsFlatAmount()
    {
        var repository = new FakeProfessionalTaxSlabRepository(
            ProfessionalTaxSlab.Create(TenantId, State, 0m, 14999m, 0m),
            ProfessionalTaxSlab.Create(TenantId, State, 15000m, null, 200m));
        var service = new ProfessionalTaxCalculationService(repository, new FakeTenantContext());

        var result = await service.Calculate(Guid.NewGuid(), State, grossWage: 25000m, CancellationToken.None);

        Assert.Equal(200m, result.Amount);
    }
}
