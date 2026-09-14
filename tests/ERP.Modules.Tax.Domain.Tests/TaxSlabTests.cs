using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxSlabs;
using Xunit;

namespace ERP.Modules.Tax.Domain.Tests;

public class TaxSlabTests
{
    private const int Fy = 2025;

    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 250000m, 500000m, 0.05m);

        Assert.Equal(Fy, slab.FinancialYearStartYear);
        Assert.Equal(TaxRegime.Old, slab.Regime);
        Assert.Equal(250000m, slab.MinIncome);
        Assert.Equal(500000m, slab.MaxIncome);
        Assert.Equal(0.05m, slab.Rate);
    }

    [Fact]
    public void Create_WithNullMaxIncome_IsOpenEnded()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 1000000m, null, 0.30m);

        Assert.Null(slab.MaxIncome);
    }

    [Fact]
    public void Create_WithNegativeMinIncome_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, -1m, 500000m, 0.05m));

    [Fact]
    public void Create_WithMaxLessThanMin_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 500000m, 250000m, 0.05m));

    [Fact]
    public void Create_WithRateAboveOne_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 0m, 500000m, 1.5m));

    [Fact]
    public void Create_WithNegativeRate_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 0m, 500000m, -0.1m));

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 250000m, 500000m, 0.05m);

        slab.Update(300000m, 600000m, 0.10m);

        Assert.Equal(300000m, slab.MinIncome);
        Assert.Equal(600000m, slab.MaxIncome);
        Assert.Equal(0.10m, slab.Rate);
    }

    // Existing slab under test is always [250000, 500000), FY 2025, Old regime.
    [Theory]
    [InlineData(0, 250000, false)]       // ends exactly where the existing one starts — touching, not overlapping
    [InlineData(249999, 300000, true)]   // overlaps
    [InlineData(500000, 750000, false)]  // starts exactly where the existing one ends — touching, not overlapping
    [InlineData(600000, 750000, false)]  // fully separate
    public void Overlaps_DetectsOverlapCorrectly(decimal minIncome, decimal maxIncome, bool expectedOverlap)
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 250000m, 500000m, 0.05m);

        Assert.Equal(expectedOverlap, slab.Overlaps(Fy, TaxRegime.Old, minIncome, maxIncome));
    }

    [Fact]
    public void Overlaps_WithOpenEndedSlab_DetectsCorrectly()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 1000000m, null, 0.30m);

        Assert.True(slab.Overlaps(Fy, TaxRegime.Old, 900000m, 1500000m));
        Assert.False(slab.Overlaps(Fy, TaxRegime.Old, 0m, 1000000m));
    }

    [Fact]
    public void Overlaps_WithDifferentFinancialYear_NeverOverlaps()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 250000m, 500000m, 0.05m);

        Assert.False(slab.Overlaps(Fy + 1, TaxRegime.Old, 250000m, 500000m));
    }

    [Fact]
    public void Overlaps_WithDifferentRegime_NeverOverlaps()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), Fy, TaxRegime.Old, 250000m, 500000m, 0.05m);

        Assert.False(slab.Overlaps(Fy, TaxRegime.New, 250000m, 500000m));
    }
}
