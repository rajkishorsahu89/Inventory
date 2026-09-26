using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using ERP.Modules.Tax.Domain.TaxDeclarations;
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

    // No declarations by default — matches every tenant/employee before this phase's
    // HRA feature is ever used, so pre-existing tests are unaffected.
    private class FakeEmployeeTaxDeclarationRepository : IEmployeeTaxDeclarationRepository
    {
        private readonly List<EmployeeTaxDeclaration> _declarations = new();

        public FakeEmployeeTaxDeclarationRepository(params EmployeeTaxDeclaration[] declarations) => _declarations.AddRange(declarations);

        public Task<EmployeeTaxDeclaration?> GetById(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_declarations.SingleOrDefault(d => d.Id == id));

        public Task<EmployeeTaxDeclaration?> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
            => Task.FromResult(_declarations.SingleOrDefault(d => d.EmployeeId == employeeId && d.FinancialYearStartYear == financialYearStartYear));

        public Task<EmployeeTaxDeclaration?> GetVerifiedForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
            => Task.FromResult(_declarations.SingleOrDefault(
                d => d.EmployeeId == employeeId && d.FinancialYearStartYear == financialYearStartYear && d.Status == TaxDeclarationStatus.Verified));

        public Task Add(EmployeeTaxDeclaration declaration, CancellationToken cancellationToken)
        {
            _declarations.Add(declaration);
            return Task.CompletedTask;
        }
    }

    // No prior-employer entries by default — matches every employee before this
    // feature is ever used, so pre-existing tests are unaffected.
    private class FakePriorEmployerIncomeRepository : IPriorEmployerIncomeRepository
    {
        private readonly List<PriorEmployerIncome> _entries = new();

        public FakePriorEmployerIncomeRepository(params PriorEmployerIncome[] entries) => _entries.AddRange(entries);

        public Task<PriorEmployerIncome?> GetById(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(_entries.SingleOrDefault(e => e.Id == id));

        public Task<IReadOnlyList<PriorEmployerIncome>> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<PriorEmployerIncome>>(_entries
                .Where(e => e.EmployeeId == employeeId && e.FinancialYearStartYear == financialYearStartYear)
                .ToList());

        public Task<IReadOnlyList<PriorEmployerIncome>> GetVerifiedForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<PriorEmployerIncome>>(_entries
                .Where(e => e.EmployeeId == employeeId && e.FinancialYearStartYear == financialYearStartYear && e.Status == PriorEmployerIncomeStatus.Verified)
                .ToList());

        public Task Add(PriorEmployerIncome entry, CancellationToken cancellationToken)
        {
            _entries.Add(entry);
            return Task.CompletedTask;
        }
    }

    private static TaxCalculationService BuildService(FakeTaxSlabRepository slabRepository, params EmployeeTaxDeclaration[] declarations)
        => new(slabRepository, new FakeEmployeeTaxDeclarationRepository(declarations), new FakePriorEmployerIncomeRepository(), new FakeTenantContext());

    private static TaxCalculationService BuildServiceWithPriorEmployerIncomes(
        FakeTaxSlabRepository slabRepository, PriorEmployerIncome[] priorEmployerIncomes, params EmployeeTaxDeclaration[] declarations)
        => new(slabRepository, new FakeEmployeeTaxDeclarationRepository(declarations), new FakePriorEmployerIncomeRepository(priorEmployerIncomes), new FakeTenantContext());

    [Fact]
    public async Task Calculate_FirstMonthOfYear_WithNoSlabsConfigured_UsesDefaultFallbackAndStandardDeduction()
    {
        var service = BuildService(new FakeTaxSlabRepository());

        // April (month 1 of FY): flat 60000/month, no YTD yet. Projected annual =
        // 60000 x 12 = 720000, minus the New regime's 75000 standard deduction (the
        // statutory default with no Verified declaration — Finance Act 2023/CBDT
        // Circular 04/2023) = 645000 taxable. Default New-regime FY2025-26 slabs: 0
        // to 3L @0%, 3-7L @5% on the remaining 345000 (=17250) -> 17250 before cess,
        // x1.04 cess = 17940 annual tax. 1/12th of that, with nothing withheld yet,
        // is this month's TDS.
        var result = await service.Calculate(
            Guid.NewGuid(), taxableMonthlyIncome: 60000m, recurringMonthlyTaxableIncome: 60000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(1495.00m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_BelowStandardDeductionThreshold_ReturnsZero()
    {
        var service = BuildService(new FakeTaxSlabRepository());

        // 15000/month annualizes to 180000, entirely absorbed by the New regime's
        // 75000 standard deduction (the default with no Verified declaration) plus
        // the 0% bracket up to 3L.
        var result = await service.Calculate(
            Guid.NewGuid(), taxableMonthlyIncome: 15000m, recurringMonthlyTaxableIncome: 15000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(0m, result.TaxAmount);
    }

    // A Verified declaration with every deduction field zeroed out — used throughout
    // this file to pin a test's regime to Old (preserving the pre-existing default
    // regime's slab tables/standard-deduction figures the surrounding math was
    // written against) without introducing any HRA/80C/80D side effect, now that an
    // employee with no declaration at all defaults to New, not Old.
    private static EmployeeTaxDeclaration VerifiedOldRegimeNoDeductions(Guid employeeId)
    {
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 0m, isMetroCity: false,
            ppfAmount: 0m, elssAmount: 0m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m,
            tuitionFeesAmount: 0m, otherSection80CAmount: 0m, section80DSelfAndFamily: 0m, section80DParents: 0m,
            regime: TaxRegime.Old);
        declaration.Verify(Guid.NewGuid());
        return declaration;
    }

    [Fact]
    public async Task Calculate_IgnoresSlabsFromAnotherTenant()
    {
        var otherTenantSlab = TaxSlab.Create(Guid.NewGuid(), FinancialYearStartYear, TaxRegime.Old, 0m, null, 0.50m);
        var employeeId = Guid.NewGuid();
        var service = BuildService(new FakeTaxSlabRepository(otherTenantSlab), VerifiedOldRegimeNoDeductions(employeeId));

        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 60000m, recurringMonthlyTaxableIncome: 60000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(4030.00m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_IgnoresSlabsFromAnotherFinancialYear()
    {
        var lastYearSlab = TaxSlab.Create(TenantId, FinancialYearStartYear - 1, TaxRegime.Old, 0m, null, 0.50m);
        var employeeId = Guid.NewGuid();
        var service = BuildService(new FakeTaxSlabRepository(lastYearSlab), VerifiedOldRegimeNoDeductions(employeeId));

        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 60000m, recurringMonthlyTaxableIncome: 60000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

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
        var employeeId = Guid.NewGuid();
        var service = BuildService(new FakeTaxSlabRepository(slabs), VerifiedOldRegimeNoDeductions(employeeId));

        // April, flat 50000/month -> projected annual 600000, minus 50000 standard
        // deduction = 550000 taxable. 0 on first 240000, 10% of 240000 (=24000) on
        // the middle slab, 20% of 70000 (=14000) above 480000 -> 38000 before cess,
        // x1.04 = 39520 annual. 1/12th, nothing withheld yet.
        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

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
        var employeeId = Guid.NewGuid();
        var service = BuildService(new FakeTaxSlabRepository(slabs), VerifiedOldRegimeNoDeductions(employeeId));
        const decimal recurring = 50000m;

        // April: first month of the FY, nothing withheld yet.
        var april = await service.Calculate(employeeId, taxableMonthlyIncome: recurring, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m, payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(3293.33m, april.TaxAmount);

        // May: no bonus, YTD carries April's actual income and tax withheld.
        var may = await service.Calculate(employeeId, taxableMonthlyIncome: recurring, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: recurring, ytdTaxDeducted: april.TaxAmount, annualBasic: 0m, annualHraReceived: 0m, payPeriodMonth: 5, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(3293.34m, may.TaxAmount);

        // June: a 100000 bonus lands. TDS rises, but nowhere near "bonus taxed as
        // if it repeats every remaining month" (which would dwarf ~3293/month).
        var juneYtdIncome = recurring * 2;
        var juneYtdTax = april.TaxAmount + may.TaxAmount;
        var june = await service.Calculate(employeeId, taxableMonthlyIncome: recurring + 100000m, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: juneYtdIncome, ytdTaxDeducted: juneYtdTax, annualBasic: 0m, annualHraReceived: 0m, payPeriodMonth: 6, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(8493.33m, june.TaxAmount);
        Assert.True(june.TaxAmount < april.TaxAmount * 12, "A single bonus month must not be taxed as if it repeated all year.");

        // July: bonus is over. TDS settles above the pre-bonus baseline (the FY's
        // total liability is genuinely higher because of the bonus, spread across
        // the remaining months) but far below June's spike.
        var julyYtdIncome = juneYtdIncome + (recurring + 100000m);
        var julyYtdTax = juneYtdTax + june.TaxAmount;
        var july = await service.Calculate(employeeId, taxableMonthlyIncome: recurring, recurringMonthlyTaxableIncome: recurring,
            ytdTaxableIncome: julyYtdIncome, ytdTaxDeducted: julyYtdTax, annualBasic: 0m, annualHraReceived: 0m, payPeriodMonth: 7, payPeriodYear: 2025, CancellationToken.None);
        Assert.Equal(5026.67m, july.TaxAmount);
        Assert.True(july.TaxAmount > april.TaxAmount, "Total FY liability is higher because of the bonus, so post-bonus months settle above the pre-bonus baseline.");
        Assert.True(july.TaxAmount < june.TaxAmount, "The bonus month itself absorbs most of the catch-up, not every following month.");
    }

    [Fact]
    public async Task Calculate_WithVerifiedDeclaration_AppliesHraExemption()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var employeeId = Guid.NewGuid();

        // Rent (180000) - 10% of basic (30000) = 150000; 50% of basic (metro) =
        // 150000; actual HRA received = 150000 — all three tie at 150000, so that's
        // the exemption (deliberately chosen to make the "least of three" formula
        // unambiguous to verify by hand).
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 180000m, isMetroCity: true,
            ppfAmount: 0m, elssAmount: 0m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m, tuitionFeesAmount: 0m, otherSection80CAmount: 0m, section80DSelfAndFamily: 0m, section80DParents: 0m, regime: TaxRegime.Old);
        declaration.Verify(Guid.NewGuid());
        var service = BuildService(new FakeTaxSlabRepository(slabs), declaration);

        // Basic 25000 + HRA 12500 + special 12500 = 50000/month gross, matching the
        // progressive test above (which had no declaration): projected annual
        // taxable before exemptions is the same 600000. Minus 50000 standard
        // deduction AND 150000 HRA exemption = 400000 taxable. 0 on first 240000,
        // 10% of 160000 (=16000) on the rest (480000 bracket never reached) -> 16000
        // before cess, x1.04 = 16640 annual. 1/12th, nothing withheld yet.
        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 300000m, annualHraReceived: 150000m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(1386.67m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_WithUnverifiedDeclaration_DoesNotApplyHraExemption()
    {
        var employeeId = Guid.NewGuid();

        // Submitted but never verified — must not affect tax, including regime
        // selection: an unverified declaration is exactly the same as no
        // declaration at all, which now defaults to New (matches the
        // Calculate_WithNewRegimeDeclaration test's 975.00 result exactly — same
        // 600000 projected annual, New regime's own 75000 standard deduction, no
        // HRA/80C/80D since neither an unverified nor a missing declaration
        // provides any).
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 180000m, isMetroCity: true,
            ppfAmount: 0m, elssAmount: 0m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m, tuitionFeesAmount: 0m, otherSection80CAmount: 0m, section80DSelfAndFamily: 0m, section80DParents: 0m, regime: TaxRegime.Old);
        var service = BuildService(new FakeTaxSlabRepository(), declaration);

        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 300000m, annualHraReceived: 150000m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(975.00m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_WithSection80Deductions_OldRegime_ReducesTaxableIncomeFurther()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var employeeId = Guid.NewGuid();

        // Same HRA setup as Calculate_WithVerifiedDeclaration_AppliesHraExemption
        // (150000 exemption), plus 100000 under 80C and 20000 under 80D (self and
        // family) -> 120000 extra deduction on top of the 50000 standard deduction
        // and 150000 HRA exemption.
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 180000m, isMetroCity: true,
            ppfAmount: 0m, elssAmount: 0m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m, tuitionFeesAmount: 0m, otherSection80CAmount: 100000m, section80DSelfAndFamily: 20000m, section80DParents: 0m, regime: TaxRegime.Old);
        declaration.Verify(Guid.NewGuid());
        var service = BuildService(new FakeTaxSlabRepository(slabs), declaration);

        // Projected annual 600000 - 50000 (standard) - 150000 (HRA) - 120000 (80C +
        // 80D) = 280000 taxable. 0 on first 240000, 10% of 40000 (=4000) on the rest
        // -> 4000 before cess, x1.04 = 4160 annual. 1/12th, nothing withheld yet.
        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 300000m, annualHraReceived: 150000m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(346.67m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_Section80CSumExceedsCap_UsesCappedAmountNotRawSum()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var employeeId = Guid.NewGuid();

        // PPF 200000 + ELSS 100000 = 300000 declared, well over the 150000 cap.
        // If the calculation engine wrongly used the raw sum instead of the capped
        // Section80CAmount, taxable income would be 850000 (98000 before cess,
        // x1.04/12 = 8493.33) instead of the correct 1000000 (128000 before cess,
        // x1.04/12 = 11093.33) — the two are far enough apart to prove which one
        // the engine actually used, not just close enough to coincidentally match.
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 0m, isMetroCity: false,
            ppfAmount: 200000m, elssAmount: 100000m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m,
            tuitionFeesAmount: 0m, otherSection80CAmount: 0m, section80DSelfAndFamily: 0m, section80DParents: 0m, regime: TaxRegime.Old);
        declaration.Verify(Guid.NewGuid());
        var service = BuildService(new FakeTaxSlabRepository(slabs), declaration);

        // April, flat 100000/month, no YTD yet -> projected annual 1200000, minus
        // 50000 standard deduction and the CAPPED 150000 (not the raw 300000) =
        // 1000000 taxable. 0 on first 240000, 10% of 240000 (=24000), 20% of 520000
        // (=104000) -> 128000 before cess, x1.04 = 133120 annual. 1/12th.
        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 100000m, recurringMonthlyTaxableIncome: 100000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(11093.33m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_WithNewRegimeDeclaration_SkipsHraAnd80CD_UsesNewRegimeSlabsAndStandardDeduction()
    {
        var employeeId = Guid.NewGuid();

        // Same rent/HRA/80C/80D figures as the Old-regime deduction test above, but
        // Regime is New — none of them should apply. Uses the DefaultSlabsCatalog's
        // New-regime table (no custom slabs configured) and the New regime's own
        // (higher) standard deduction of 75000.
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 180000m, isMetroCity: true,
            ppfAmount: 0m, elssAmount: 0m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m, tuitionFeesAmount: 0m, otherSection80CAmount: 100000m, section80DSelfAndFamily: 20000m, section80DParents: 0m, regime: TaxRegime.New);
        declaration.Verify(Guid.NewGuid());
        var service = BuildService(new FakeTaxSlabRepository(), declaration);

        // Projected annual 600000 - 75000 (New regime standard deduction only, no
        // HRA/80C/80D) = 525000 taxable. New regime: 0 on first 300000, 5% of
        // 225000 (=11250) on the rest -> 11250 before cess, x1.04 = 11700 annual.
        // 1/12th, nothing withheld yet.
        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 300000m, annualHraReceived: 150000m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(975.00m, result.TaxAmount);
    }

    [Fact]
    public async Task GetAnnualBreakup_WithNoDeclaration_UsesDefaultSlabsAndZeroExemptions()
    {
        var service = BuildService(new FakeTaxSlabRepository());
        var employeeId = Guid.NewGuid();

        // 12 months of Basic 30000 + HRA 12000 = 42000/month gross -> 504000 annual.
        // No declaration -> HRA exemption 0, and regime defaults to New (the
        // statutory default with no Verified declaration — Finance Act 2023/CBDT
        // Circular 04/2023), whose own standard deduction is 75000 (FY2025 New).
        // Taxable = 504000 - 75000 = 429000. Default New-regime slabs: 0 on first
        // 300000, 5% of the remaining 129000 (=6450) -> 6450 before cess, x1.04 =
        // 6708.00.
        var result = await service.GetAnnualBreakup(
            employeeId, FinancialYearStartYear, annualGrossIncome: 504000m, annualBasic: 360000m, annualHraReceived: 144000m,
            CancellationToken.None);

        Assert.Equal(504000m, result.GrossSalary);
        Assert.Equal(75000m, result.StandardDeduction);
        Assert.Equal(0m, result.HraExemption);
        Assert.Equal(0m, result.Section80CAmount);
        Assert.Equal(0m, result.Section80DAmount);
        Assert.Equal(429000m, result.TaxableIncome);
        Assert.Equal(6708.00m, result.TotalTaxLiability);
        Assert.Equal("New", result.Regime);
    }

    [Fact]
    public async Task GetAnnualBreakup_WithVerifiedDeclaration_AppliesHraAndSection80Deductions()
    {
        var employeeId = Guid.NewGuid();

        // Same HRA setup as Calculate_WithVerifiedDeclaration_AppliesHraExemption
        // (rent 180000, metro, basic 300000 annual -> 150000 exemption), plus
        // 100000 under 80C and 20000 under 80D.
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 180000m, isMetroCity: true,
            ppfAmount: 0m, elssAmount: 0m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m, tuitionFeesAmount: 0m, otherSection80CAmount: 100000m, section80DSelfAndFamily: 20000m, section80DParents: 0m, regime: TaxRegime.Old);
        declaration.Verify(Guid.NewGuid());
        var service = BuildService(new FakeTaxSlabRepository(), declaration);

        // 504000 gross - 50000 standard - 150000 HRA - 120000 (80C+80D) = 184000
        // taxable, entirely within the default 0% bracket (below 250000) -> zero tax.
        var result = await service.GetAnnualBreakup(
            employeeId, FinancialYearStartYear, annualGrossIncome: 504000m, annualBasic: 300000m, annualHraReceived: 150000m,
            CancellationToken.None);

        Assert.Equal(150000m, result.HraExemption);
        Assert.Equal(100000m, result.Section80CAmount);
        Assert.Equal(20000m, result.Section80DAmount);
        Assert.Equal(184000m, result.TaxableIncome);
        Assert.Equal(0m, result.TotalTaxLiability);
    }

    [Fact]
    public async Task Calculate_WithVerifiedPriorEmployerIncome_ReducesTdsByPriorEmployerTaxDeducted()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var employeeId = Guid.NewGuid();

        // Same shape as Calculate_WithConfiguredSlabs_ComputesProgressivelyAfterStandardDeduction
        // (April, flat 50000/month -> 600000 base projection), plus a Verified
        // prior-employer entry: 200000 already earned, 2000 already withheld before
        // this employee joined. Projected annual = 600000 + 200000 = 800000, minus
        // 50000 standard deduction = 750000 taxable. 0 on first 240000, 10% of
        // 240000 (=24000) on the middle slab, 20% of 270000 (=54000) above 480000 ->
        // 78000 before cess, x1.04 = 81120 annual. 1/12th (=6760) minus the 2000
        // already withheld by the prior employer.
        var priorEmployerIncome = PriorEmployerIncome.Submit(TenantId, employeeId, FinancialYearStartYear, "Acme Corp", 200000m, 2000m);
        priorEmployerIncome.Verify(Guid.NewGuid());
        var service = BuildServiceWithPriorEmployerIncomes(
            new FakeTaxSlabRepository(slabs), [priorEmployerIncome], VerifiedOldRegimeNoDeductions(employeeId));

        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(4760.00m, result.TaxAmount);
    }

    [Fact]
    public async Task Calculate_WithUnverifiedPriorEmployerIncome_DoesNotAffectTds()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var employeeId = Guid.NewGuid();

        // Submitted but never verified -> must not affect tax, same as no entry at
        // all (matches Calculate_WithConfiguredSlabs_ComputesProgressivelyAfterStandardDeduction's
        // 3293.33 result exactly).
        var priorEmployerIncome = PriorEmployerIncome.Submit(TenantId, employeeId, FinancialYearStartYear, "Acme Corp", 200000m, 2000m);
        var service = BuildServiceWithPriorEmployerIncomes(
            new FakeTaxSlabRepository(slabs), [priorEmployerIncome], VerifiedOldRegimeNoDeductions(employeeId));

        var result = await service.Calculate(
            employeeId, taxableMonthlyIncome: 50000m, recurringMonthlyTaxableIncome: 50000m,
            ytdTaxableIncome: 0m, ytdTaxDeducted: 0m, annualBasic: 0m, annualHraReceived: 0m,
            payPeriodMonth: 4, payPeriodYear: 2025, CancellationToken.None);

        Assert.Equal(3293.33m, result.TaxAmount);
    }

    [Fact]
    public async Task GetAnnualBreakup_WithVerifiedPriorEmployerIncome_CombinesForTaxableIncomeButKeepsGrossSalarySeparate()
    {
        var slabs = new[]
        {
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 0m, 240000m, 0m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 240000m, 480000m, 0.10m),
            TaxSlab.Create(TenantId, FinancialYearStartYear, TaxRegime.Old, 480000m, null, 0.20m),
        };
        var employeeId = Guid.NewGuid();

        // 300000 gross from this employer + 300000 from a Verified prior employer =
        // 600000 combined, minus 50000 standard deduction = 550000 taxable. 0 on
        // first 240000, 10% of 240000 (=24000), 20% of 70000 (=14000) above 480000
        // -> 38000 before cess, x1.04 = 39520.
        var priorEmployerIncome = PriorEmployerIncome.Submit(TenantId, employeeId, FinancialYearStartYear, "Acme Corp", 300000m, 10000m);
        priorEmployerIncome.Verify(Guid.NewGuid());
        var service = BuildServiceWithPriorEmployerIncomes(
            new FakeTaxSlabRepository(slabs), [priorEmployerIncome], VerifiedOldRegimeNoDeductions(employeeId));

        var result = await service.GetAnnualBreakup(
            employeeId, FinancialYearStartYear, annualGrossIncome: 300000m, annualBasic: 0m, annualHraReceived: 0m, CancellationToken.None);

        Assert.Equal(300000m, result.GrossSalary);
        Assert.Equal(300000m, result.PriorEmployerIncome);
        Assert.Equal(10000m, result.PriorEmployerTaxDeducted);
        Assert.Equal(550000m, result.TaxableIncome);
        Assert.Equal(39520.00m, result.TotalTaxLiability);
    }

    [Fact]
    public async Task GetAnnualBreakup_BelowSurchargeThreshold_NoSurcharge()
    {
        var employeeId = Guid.NewGuid();
        var service = BuildService(new FakeTaxSlabRepository(), VerifiedOldRegimeNoDeductions(employeeId));

        // Taxable income lands exactly at 50,00,000 (the threshold itself) — surcharge
        // applies only to income STRICTLY ABOVE 50L, so this must be zero.
        // Default Old-regime slabs: 0 on first 250000, 5% of 250000 (=12500), 20% of
        // 500000 (=100000), 30% of the remaining 4000000 (=1200000) -> 1312500 before
        // cess, x1.04 = 1365000.
        var result = await service.GetAnnualBreakup(
            employeeId, FinancialYearStartYear, annualGrossIncome: 5050000m, annualBasic: 0m, annualHraReceived: 0m,
            CancellationToken.None);

        Assert.Equal(5000000m, result.TaxableIncome);
        Assert.Equal(0m, result.Surcharge);
        Assert.Equal(1365000.00m, result.TotalTaxLiability);
    }

    [Fact]
    public async Task GetAnnualBreakup_JustAboveSurchargeThreshold_AppliesMarginalRelief()
    {
        var employeeId = Guid.NewGuid();
        var service = BuildService(new FakeTaxSlabRepository(), VerifiedOldRegimeNoDeductions(employeeId));

        // Taxable income 51,00,000 — just above the 50L/10% surcharge threshold.
        // Slab tax: 0 on first 250000, 5% of 250000 (=12500), 20% of 500000
        // (=100000), 30% of the remaining 4100000 (=1230000) -> 1342500.
        // Surcharge before relief: 1342500 x 10% = 134250.
        // Tax AT the 50L threshold (surcharge-free, since nothing applies below it):
        // 1312500. Total before relief: 1342500+134250=1476750. The extra income
        // over the threshold is only 100000, but total would have risen by
        // 1476750-1312500=164250 — marginal relief caps the rise at the extra
        // income, so relief = 164250-100000 = 64250, final surcharge = 134250-64250
        // = 70000. Total with cess: (1342500+70000) x 1.04 = 1469000.
        var result = await service.GetAnnualBreakup(
            employeeId, FinancialYearStartYear, annualGrossIncome: 5150000m, annualBasic: 0m, annualHraReceived: 0m,
            CancellationToken.None);

        Assert.Equal(5100000m, result.TaxableIncome);
        Assert.Equal(70000.00m, result.Surcharge);
        Assert.Equal(1469000.00m, result.TotalTaxLiability);
    }

    [Fact]
    public async Task GetAnnualBreakup_WellAboveSurchargeThreshold_NoReliefNeeded()
    {
        var employeeId = Guid.NewGuid();
        var service = BuildService(new FakeTaxSlabRepository(), VerifiedOldRegimeNoDeductions(employeeId));

        // Taxable income 2.5 Cr — deep in the 2Cr/25% bracket, far enough above the
        // threshold that marginal relief doesn't reduce anything (plain tax x rate).
        // Slab tax: 12500 + 100000 + 30% of 24000000 (=7200000) = 7312500. Surcharge
        // before relief: 7312500 x 25% = 1828125. Tax at the 2Cr threshold (using
        // the PRIOR 15% surcharge rate): 5812500 x 1.15 = 6684375. Extra income over
        // threshold = 5000000, actual increase = 9140625-6684375 = 2456250, well
        // under the 5000000 cap -> relief = 0, surcharge stays 1828125. Total with
        // cess: (7312500+1828125) x 1.04 = 9506250.
        var result = await service.GetAnnualBreakup(
            employeeId, FinancialYearStartYear, annualGrossIncome: 25050000m, annualBasic: 0m, annualHraReceived: 0m,
            CancellationToken.None);

        Assert.Equal(25000000m, result.TaxableIncome);
        Assert.Equal(1828125.00m, result.Surcharge);
        Assert.Equal(9506250.00m, result.TotalTaxLiability);
    }

    [Fact]
    public async Task GetAnnualBreakup_NewRegimeAboveTwoCrore_CapsSurchargeAt25PercentNeverReaching37()
    {
        var employeeId = Guid.NewGuid();
        var declaration = EmployeeTaxDeclaration.Submit(
            TenantId, employeeId, FinancialYearStartYear, rentPaidAnnual: 0m, isMetroCity: false,
            ppfAmount: 0m, elssAmount: 0m, lifeInsurancePremiumAmount: 0m, homeLoanPrincipalAmount: 0m, tuitionFeesAmount: 0m, otherSection80CAmount: 0m, section80DSelfAndFamily: 0m, section80DParents: 0m, regime: TaxRegime.New);
        declaration.Verify(Guid.NewGuid());
        var service = BuildService(new FakeTaxSlabRepository(), declaration);

        // Taxable income 6 Cr under New Regime — Old Regime's 5Cr/37% bracket would
        // apply here, but New Regime's surcharge catalog has NO 37% bracket (Budget
        // 2023 capped it at 25%), so this must stay at 25% despite the huge income.
        // Default New-regime slabs: 0 on first 300000, 5% of 400000 (=20000), 10% of
        // 300000 (=30000), 15% of 200000 (=30000), 20% of 300000 (=60000), 30% of the
        // remaining 58500000 (=17550000) -> 17690000 before surcharge/cess.
        // Surcharge before relief: 17690000 x 25% = 4422500. Tax at the 2Cr
        // threshold (using the prior 15% rate): 5690000 x 1.15 = 6543500. Extra
        // income over threshold = 40000000, actual increase = 22112500-6543500 =
        // 15569000, well under the cap -> relief = 0. Total with cess:
        // (17690000+4422500) x 1.04 = 22997000.
        var result = await service.GetAnnualBreakup(
            employeeId, FinancialYearStartYear, annualGrossIncome: 60075000m, annualBasic: 0m, annualHraReceived: 0m,
            CancellationToken.None);

        Assert.Equal(60000000m, result.TaxableIncome);
        Assert.Equal(4422500.00m, result.Surcharge);
        Assert.Equal(22997000.00m, result.TotalTaxLiability);
    }
}
