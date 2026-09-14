using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Modules.Tax.Infrastructure;
using Xunit;

namespace ERP.Modules.Tax.Tests;

public class TaxCalculationServiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    // Any month/year in FY 2025-26 (Apr 2025 - Mar 2026) — DefaultSlabsCatalog is
    // seeded for FinancialYearStartYear 2025.
    private const int PayPeriodMonth = 6;
    private const int PayPeriodYear = 2025;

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

        public Task<IReadOnlyList<TaxSlab>> GetForTenant(Guid tenantId, int financialYearStartYear, TaxRegime regime, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<TaxSlab>>(_slabs
                .Where(s => s.TenantId == tenantId && s.FinancialYearStartYear == financialYearStartYear && s.Regime == regime)
                .ToList());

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

        // Default Old-regime FY2025-26 fallback: 0% to 2.5L, 5% 2.5L-5L, ... Monthly
        // income 30000 annualizes (x12) to 360000 -> 5% of (360000-250000)=110000
        // = 5500 annual tax -> 5500/12 = 458.33 monthly.
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 30000m, PayPeriodMonth, PayPeriodYear, CancellationToken.None);

        Assert.Equal(458.33m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_BelowDefaultThreshold_ReturnsZero()
    {
        var service = new TaxCalculationService(new FakeTaxSlabRepository(), new FakeTenantContext());

        // Monthly 15000 annualizes to 180000, under the 2.5L 0% threshold.
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 15000m, PayPeriodMonth, PayPeriodYear, CancellationToken.None);

        Assert.Equal(0m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_WithConfiguredSlabs_ComputesProgressively()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, 2025, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, 2025, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, 2025, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var service = new TaxCalculationService(new FakeTaxSlabRepository(slabs), new FakeTenantContext());

        // Monthly income 50000 annualizes to 600000: 0 on the first 240000, 10% of
        // 240000 (=24000) on the middle slab, 20% of 120000 (=24000) above 480000 ->
        // 48000 annual tax -> 4000/month. (Annualizing both the income and the slab
        // boundaries by the same factor and then de-annualizing the tax reproduces
        // the original flat monthly-slab result for a non-varying income — the same
        // property confirmed against real data by the AddFinancialYearAndRegimeTo-
        // TaxSlabs migration's backfill.)
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 50000m, PayPeriodMonth, PayPeriodYear, CancellationToken.None);

        Assert.Equal(4000m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_IgnoresSlabsFromAnotherTenant()
    {
        var otherTenantSlab = TaxSlab.Create(Guid.NewGuid(), 2025, TaxRegime.Old, 0m, null, 0.50m);
        var service = new TaxCalculationService(new FakeTaxSlabRepository(otherTenantSlab), new FakeTenantContext());

        // GetForTenant filters by tenant, so with only another tenant's slab
        // present, this tenant has none configured -> falls back to the default.
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 30000m, PayPeriodMonth, PayPeriodYear, CancellationToken.None);

        Assert.Equal(458.33m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_IgnoresSlabsFromAnotherFinancialYear()
    {
        var lastYearSlab = TaxSlab.Create(TenantId, 2024, TaxRegime.Old, 0m, null, 0.50m);
        var service = new TaxCalculationService(new FakeTaxSlabRepository(lastYearSlab), new FakeTenantContext());

        // A slab configured for FY 2024-25 must not apply to a PayPeriodYear/Month
        // that resolves to FY 2025-26 -> falls back to the default for that FY.
        var result = await service.Calculate(Guid.NewGuid(), taxableMonthlyIncome: 30000m, PayPeriodMonth, PayPeriodYear, CancellationToken.None);

        Assert.Equal(458.33m, result.TaxAmount);
    }
}
