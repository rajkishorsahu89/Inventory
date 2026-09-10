using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.TaxSlabs;
using Xunit;

namespace ERP.Modules.Tax.Domain.Tests;

public class TaxSlabTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), 25000m, 50000m, 0.05m);

        Assert.Equal(25000m, slab.MinIncome);
        Assert.Equal(50000m, slab.MaxIncome);
        Assert.Equal(0.05m, slab.Rate);
    }

    [Fact]
    public void Create_WithNullMaxIncome_IsOpenEnded()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), 100000m, null, 0.20m);

        Assert.Null(slab.MaxIncome);
    }

    [Fact]
    public void Create_WithNegativeMinIncome_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), -1m, 50000m, 0.05m));

    [Fact]
    public void Create_WithMaxLessThanMin_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), 50000m, 25000m, 0.05m));

    [Fact]
    public void Create_WithRateAboveOne_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), 0m, 50000m, 1.5m));

    [Fact]
    public void Create_WithNegativeRate_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => TaxSlab.Create(Guid.NewGuid(), 0m, 50000m, -0.1m));

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), 25000m, 50000m, 0.05m);

        slab.Update(30000m, 60000m, 0.10m);

        Assert.Equal(30000m, slab.MinIncome);
        Assert.Equal(60000m, slab.MaxIncome);
        Assert.Equal(0.10m, slab.Rate);
    }

    // Existing slab under test is always [25000, 50000).
    [Theory]
    [InlineData(0, 25000, false)]      // ends exactly where the existing one starts — touching, not overlapping
    [InlineData(24999, 30000, true)]   // overlaps
    [InlineData(50000, 75000, false)]  // starts exactly where the existing one ends — touching, not overlapping
    [InlineData(60000, 75000, false)]  // fully separate
    public void Overlaps_DetectsOverlapCorrectly(decimal minIncome, decimal maxIncome, bool expectedOverlap)
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), 25000m, 50000m, 0.05m);

        Assert.Equal(expectedOverlap, slab.Overlaps(minIncome, maxIncome));
    }

    [Fact]
    public void Overlaps_WithOpenEndedSlab_DetectsCorrectly()
    {
        var slab = TaxSlab.Create(Guid.NewGuid(), 100000m, null, 0.20m);

        Assert.True(slab.Overlaps(90000m, 150000m));
        Assert.False(slab.Overlaps(0m, 100000m));
    }
}
