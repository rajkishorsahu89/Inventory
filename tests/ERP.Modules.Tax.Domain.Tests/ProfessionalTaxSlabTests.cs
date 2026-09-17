using ERP.BuildingBlocks.Domain;
using ERP.Modules.Tax.Domain.ProfessionalTaxSlabs;
using Xunit;

namespace ERP.Modules.Tax.Domain.Tests;

public class ProfessionalTaxSlabTests
{
    private const string State = "Karnataka";

    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var slab = ProfessionalTaxSlab.Create(Guid.NewGuid(), State, 15000m, null, 200m);

        Assert.Equal(State, slab.State);
        Assert.Equal(15000m, slab.MinIncome);
        Assert.Null(slab.MaxIncome);
        Assert.Equal(200m, slab.Amount);
    }

    [Fact]
    public void Create_WithEmptyState_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => ProfessionalTaxSlab.Create(Guid.NewGuid(), "", 15000m, null, 200m));

    [Fact]
    public void Create_WithNegativeMinIncome_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => ProfessionalTaxSlab.Create(Guid.NewGuid(), State, -1m, 15000m, 0m));

    [Fact]
    public void Create_WithMaxLessThanMin_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => ProfessionalTaxSlab.Create(Guid.NewGuid(), State, 15000m, 10000m, 200m));

    [Fact]
    public void Create_WithNegativeAmount_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => ProfessionalTaxSlab.Create(Guid.NewGuid(), State, 0m, 15000m, -1m));

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var slab = ProfessionalTaxSlab.Create(Guid.NewGuid(), State, 15000m, null, 200m);

        slab.Update(20000m, null, 300m);

        Assert.Equal(20000m, slab.MinIncome);
        Assert.Equal(300m, slab.Amount);
    }

    [Theory]
    [InlineData(0, 15000, false)]     // touching, not overlapping
    [InlineData(10000, 20000, true)]  // overlaps
    [InlineData(20000, 30000, true)]  // within the open-ended band
    public void Overlaps_DetectsOverlapCorrectly(decimal minIncome, decimal maxIncome, bool expectedOverlap)
    {
        var slab = ProfessionalTaxSlab.Create(Guid.NewGuid(), State, 15000m, null, 200m);

        Assert.Equal(expectedOverlap, slab.Overlaps(State, minIncome, maxIncome));
    }

    [Fact]
    public void Overlaps_WithDifferentState_NeverOverlaps()
    {
        var slab = ProfessionalTaxSlab.Create(Guid.NewGuid(), State, 15000m, null, 200m);

        Assert.False(slab.Overlaps("Maharashtra", 15000m, null));
    }
}
