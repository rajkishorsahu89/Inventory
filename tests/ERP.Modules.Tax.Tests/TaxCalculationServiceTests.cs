using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Modules.Tax.Infrastructure;
using Xunit;

namespace ERP.Modules.Tax.Tests;

public class TaxCalculationServiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    private class FakeTenantContext : ITenantContext
    {
        public Guid TenantId => TaxCalculationServiceTests.TenantId;
    }

    // Minimal in-memory fake — this test is about the progressive-calculation math,
    // not EF Core, so a real DbContext would only add noise.
    private class FakeTaxSlabRepository : ITaxSlabRepository
    {
        private readonly List<TaxSlab> _slabs = new();

        public FakeTaxSlabRepository(params TaxSlab[] slabs) => _slabs.AddRange(slabs);

        public Task<TaxSlab?> GetById(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_slabs.SingleOrDefault(s => s.Id == id));

        public Task<IReadOnlyList<TaxSlab>> GetAllForTenant(Guid tenantId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<TaxSlab>>(_slabs.Where(s => s.TenantId == tenantId).ToList());

        public Task Add(TaxSlab slab, CancellationToken cancellationToken)
        {
            _slabs.Add(slab);
            return Task.CompletedTask;
        }

        public Task Remove(TaxSlab slab, CancellationToken cancellationToken)
        {
            _slabs.Remove(slab);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Calculate_WithNoSlabsConfigured_UsesDefaultFallback()
    {
        var service = new TaxCalculationService(new FakeTaxSlabRepository(), new FakeTenantContext());

        // Default fallback: 0% up to 25000, 5% 25000-50000, 10% above 50000.
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 35000m, CancellationToken.None);

        Assert.Equal(500m, result.TaxAmount); // 5% of (35000 - 25000)
    }

    [Fact]
    public async Task Calculate_BelowDefaultThreshold_ReturnsZero()
    {
        var service = new TaxCalculationService(new FakeTaxSlabRepository(), new FakeTenantContext());

        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 20000m, CancellationToken.None);

        Assert.Equal(0m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_WithConfiguredSlabs_ComputesProgressively()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, 0m, 20000m, 0m),
            TaxSlab.Create(TenantId, 20000m, 40000m, 0.10m),
            TaxSlab.Create(TenantId, 40000m, null, 0.20m),
        };
        var service = new TaxCalculationService(new FakeTaxSlabRepository(slabs), new FakeTenantContext());

        // Income 50000: 0 on first 20000, 10% of 20000 (=2000) on the middle slab,
        // 20% of 10000 (=2000) on the excess above 40000 -> 4000 total.
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 50000m, CancellationToken.None);

        Assert.Equal(4000m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_IgnoresSlabsFromAnotherTenant()
    {
        var otherTenantSlab = TaxSlab.Create(Guid.NewGuid(), 0m, null, 0.50m);
        var service = new TaxCalculationService(new FakeTaxSlabRepository(otherTenantSlab), new FakeTenantContext());

        // GetAllForTenant filters by tenant, so with only another tenant's slab
        // present, this tenant has none configured -> falls back to the default.
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 35000m, CancellationToken.None);

        Assert.Equal(500m, result.TaxAmount);
    }
}
