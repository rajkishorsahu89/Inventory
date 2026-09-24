using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Reimbursements;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class ReimbursementPolicyTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Food, 500m, 1000m);

        Assert.Equal(ReimbursementCategory.Food, policy.Category);
        Assert.Equal(500m, policy.AutoApproveLimit);
        Assert.Equal(1000m, policy.ReceiptRequiredAbove);
    }

    [Fact]
    public void Create_WithZeroLimit_Succeeds()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Travel, 0m, 0m);

        Assert.Equal(0m, policy.AutoApproveLimit);
        Assert.Equal(0m, policy.ReceiptRequiredAbove);
    }

    [Fact]
    public void Create_WithNegativeLimit_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Travel, -1m, 0m));

    [Fact]
    public void Create_WithNegativeReceiptThreshold_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Travel, 0m, -1m));

    [Fact]
    public void Update_ChangesLimitAndThreshold()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Internet, 1000m, 500m);

        policy.Update(2000m, 1500m);

        Assert.Equal(2000m, policy.AutoApproveLimit);
        Assert.Equal(1500m, policy.ReceiptRequiredAbove);
    }

    [Fact]
    public void Update_WithNegativeLimit_ThrowsDomainException()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Internet, 1000m, 0m);

        Assert.Throws<DomainException>(() => policy.Update(-5m, 0m));
    }

    [Theory]
    [InlineData(0, 100, false)]
    [InlineData(1000, 1000, false)]
    [InlineData(1000, 1000.01, true)]
    public void RequiresReceiptFor_ComparesAgainstThreshold(decimal threshold, decimal amount, bool expected)
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Medical, 0m, threshold);

        Assert.Equal(expected, policy.RequiresReceiptFor(amount));
    }
}
