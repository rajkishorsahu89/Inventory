using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.TaxSlabs;
using ERP.Modules.Tax.Infrastructure;
using Xunit;

namespace ERP.Modules.Tax.Tests;

public class TaxCalculationServiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private const int FinancialYearStartYear = 2025;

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
    public async Task Calculate_FirstMonthOfYear_WithNoSlabsConfigured_UsesDefaultFallbackAndStandardDeduction()
    {
        var service = new TaxCalculationService(new FakeTaxSlabRepository(), new FakeTenantContext());

        // April (month 1 of FY): flat 60000/month, no YTD yet. Projected annual =
        // 60000 x 12 = 720000, minus the 50000 standard deduction = 670000 taxable.
        // Default Old-regime FY2025-26 slabs: 0 to 2.5L @0%, 2.5-5L @5% (=12500),
        // 5-10L @20% on the remaining 1.7L (=34000) -> 46500 before cess, x1.04 cess
        // = 48360 annual tax. 1/12th of that, with nothing withheld yet, is this
        // month's TDS.
        var result = await service.Calculate(
            Guid.NewGuid(), taxableMonthlyIncome: 60000m, recurringMonthlyTaxableIncome: 60000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(4030.00m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_BelowStandardDeductionThreshold_ReturnsZero()
    {
        var service = new TaxCalculationService(new FakeTaxSlabRepository(), new FakeTenantContext());

        // 15000/month annualizes to 180000, entirely absorbed by the 50000 standard
        // deduction plus the 0% bracket.
        var result = await service.Calculate(
            Guid.NewGuid(), taxableMonthlyIncome: 15000m, recurringMonthlyTaxableIncome: 15000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(0m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_IgnoresSlabsFromAnotherTenant()
    {
        var otherTenantSlab = TaxSlab.Create(Guid.NewGuid(), FinancialYearStartYear, TaxRegime.Old, 0m, null, 0.50m);
        var service = new TaxCalculationService(new FakeTaxSlabRepository(otherTenantSlab), new FakeTenantContext());

        var result = await service.Calculate(
            Guid.NewGuid(), taxableMonthlyIncome: 60000m, recurringMonthlyTaxableIncome: 60000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(4030.00m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_IgnoresSlabsFromAnotherFinancialYear()
    {
        var lastYearSlab = TaxSlab.Create(TenantId, FinancialYearStartYear - 1, TaxRegime.Old, 0m, null, 0.50m);
        var service = new TaxCalculationService(new FakeTaxSlabRepository(lastYearSlab), new FakeTenantContext());

        var result = await service.Calculate(
            Guid.NewGuid(), taxableMonthlyIncome: 60000m, recurringMonthlyTaxableIncome: 60000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(4030.00m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_WithConfiguredSlabs_ComputesProgressivelyAfterStandardDeduction()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var service = new TaxCalculationService(new FakeTaxSlabRepository(slabs), new FakeTenantContext());

        // April, flat 50000/month -> projected annual 600000, minus 50000 standard
        // deduction = 550000 taxable. 0 on first 240000, 10% of 240000 (=24000) on
        // the middle slab, 20% of 70000 (=14000) above 480000 -> 38000 before cess,
        // x1.04 = 39520 annual. 1/12th, nothing withheld yet.
        var result = await service.Calculate(
            Guid.NewGuid(), taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(3293.33m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_BonusMidYear_SpikesThatMonthThenSettlesHigherNotRepeated()
    {
        // Same 3-bracket annual table as the progressive test above, used across
        // four consecutive months to show the YTD/projection method self-correcting
        // for a one-off bonus — the whole point of this phase over the old flat
        // "this month x 12" placeholder, which would have taxed every remaining
        // month of the year as if the bonus repeated.
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var service = new TaxCalculationService(new FakeTaxSlabRepository(slabs), new FakeTenantContext());
        var employeeId = Guid.NewGuid();
        const decimal recurring = 50000m;

        // April: first month of the FY, nothing withheld yet.
        var april = await service.Calculate(employeeId, taxableMonthlyIncome: recurring, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(3293.33m, april.TaxAmount);

        // May: no bonus, YTD carries April's actual income and tax withheld.
        var may = await service.Calculate(employeeId, taxableMonthlyIncome: recurring, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: recurring, ytdTaxDeducted: april.TaxAmount, payPeriodMonth: 5, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(3293.34m, may.TaxAmount);

        // June: a 100000 bonus lands. TDS rises, but nowhere near "bonus taxed as
        // if it repeats every remaining month" (which would dwarf ~3293/month).
        var juneYtdIncome = recurring * 2;
        var juneYtdTax = april.TaxAmount + may.TaxAmount;
        var june = await service.Calculate(employeeId, taxableMonthlyIncome: recurring + 100000m, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: juneYtdIncome, ytdTaxDeducted: juneYtdTax, payPeriodMonth: 6, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(8493.33m, june.TaxAmount);
        Assert.True(june.TaxAmount < april.TaxAmount * 12, "A single bonus month must not be taxed as if it repeated all year.");

        // July: bonus is over. TDS settles above the pre-bonus baseline (the FY's
        // total liability is genuinely higher because of the bonus, spread across
        // the remaining months) but far below June's spike.
        var julyYtdIncome = juneYtdIncome + (recurring + 100000m);
        var julyYtdTax = juneYtdTax + june.TaxAmount;
        var july = await service.Calculate(employeeId, taxableMonthlyIncome: recurring, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: julyYtdIncome, ytdTaxDeducted: julyYtdTax, payPeriodMonth: 7, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(5026.67m, july.TaxAmount);
        Assert.True(july.TaxAmount > april.TaxAmount, "Total FY liability is higher because of the bonus, so post-bonus months settle above the pre-bonus baseline.");
        Assert.True(july.TaxAmount < june.TaxAmount, "The bonus month itself absorbs most of the catch-up, not every following month.");
    }
}
