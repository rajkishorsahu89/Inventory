using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Assets;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class AssetTests
{
    private static Asset CreateAsset()
        => Asset.Create(Guid.NewGuid(), "LAP-0001", "Dell Latitude 5420", AssetCategory.Laptop, "SN12345", AssetCondition.New);

    [Fact]
    public void Create_WithValidData_StartsAvailable()
    {
        var asset = CreateAsset();

        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Null(asset.CurrentEmployeeId);
    }

    [Fact]
    public void Create_WithBlankAssetTag_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            Asset.Create(Guid.NewGuid(), " ", "Dell Latitude 5420", AssetCategory.Laptop, null, AssetCondition.New));

    [Fact]
    public void Issue_WhenAvailable_SetsCurrentEmployee()
    {
        var asset = CreateAsset();
        var employeeId = Guid.NewGuid();

        asset.Issue(employeeId);

        Assert.Equal(AssetStatus.Issued, asset.Status);
        Assert.Equal(employeeId, asset.CurrentEmployeeId);
        Assert.NotNull(asset.IssuedAt);
    }

    [Fact]
    public void Issue_WhenAlreadyIssued_ThrowsDomainException()
    {
        var asset = CreateAsset();
        asset.Issue(Guid.NewGuid());

        Assert.Throws<DomainException>(() => asset.Issue(Guid.NewGuid()));
    }

    [Fact]
    public void Return_WhenIssued_ClearsCurrentEmployeeAndUpdatesCondition()
    {
        var asset = CreateAsset();
        asset.Issue(Guid.NewGuid());

        asset.Return(AssetCondition.Fair);

        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Null(asset.CurrentEmployeeId);
        Assert.Null(asset.IssuedAt);
        Assert.Equal(AssetCondition.Fair, asset.Condition);
    }

    [Fact]
    public void Return_WhenNotIssued_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => CreateAsset().Return(AssetCondition.Good));

    [Fact]
    public void Return_WhenDamaged_SetsDamagedStatusNotAvailable()
    {
        var asset = CreateAsset();
        asset.Issue(Guid.NewGuid());

        asset.Return(AssetCondition.Damaged);

        Assert.Equal(AssetStatus.Damaged, asset.Status);
        Assert.Equal(AssetCondition.Damaged, asset.Condition);
    }

    [Fact]
    public void Issue_WhenDamaged_ThrowsDomainException()
    {
        var asset = CreateAsset();
        asset.Issue(Guid.NewGuid());
        asset.Return(AssetCondition.Damaged);

        Assert.Throws<DomainException>(() => asset.Issue(Guid.NewGuid()));
    }

    [Fact]
    public void MarkRepaired_WhenDamaged_SetsAvailableAndGoodCondition()
    {
        var asset = CreateAsset();
        asset.Issue(Guid.NewGuid());
        asset.Return(AssetCondition.Damaged);

        asset.MarkRepaired();

        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Equal(AssetCondition.Good, asset.Condition);
    }

    [Fact]
    public void MarkRepaired_WhenNotDamaged_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => CreateAsset().MarkRepaired());

    [Fact]
    public void Retire_WhenDamaged_SetsRetiredStatus()
    {
        var asset = CreateAsset();
        asset.Issue(Guid.NewGuid());
        asset.Return(AssetCondition.Damaged);

        asset.Retire();

        Assert.Equal(AssetStatus.Retired, asset.Status);
    }

    [Fact]
    public void Retire_WhenIssued_ThrowsDomainException()
    {
        var asset = CreateAsset();
        asset.Issue(Guid.NewGuid());

        Assert.Throws<DomainException>(() => asset.Retire());
    }

    [Fact]
    public void Retire_WhenAvailable_SetsRetiredStatus()
    {
        var asset = CreateAsset();

        asset.Retire();

        Assert.Equal(AssetStatus.Retired, asset.Status);
    }
}
