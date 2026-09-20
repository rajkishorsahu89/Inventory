using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.Reimbursements;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class ReimbursementPolicyTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Food, 500m);

        Assert.Equal(ReimbursementCategory.Food, policy.Category);
        Assert.Equal(500m, policy.AutoApproveLimit);
    }

    [Fact]
    public void Create_WithZeroLimit_Succeeds()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Travel, 0m);

        Assert.Equal(0m, policy.AutoApproveLimit);
    }

    [Fact]
    public void Create_WithNegativeLimit_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Travel, -1m));

    [Fact]
    public void UpdateLimit_ChangesLimit()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Internet, 1000m);

        policy.UpdateLimit(2000m);

        Assert.Equal(2000m, policy.AutoApproveLimit);
    }

    [Fact]
    public void UpdateLimit_WithNegativeLimit_ThrowsDomainException()
    {
        var policy = ReimbursementPolicy.Create(Guid.NewGuid(), ReimbursementCategory.Internet, 1000m);

        Assert.Throws<DomainException>(() => policy.UpdateLimit(-5m));
    }
}
