using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Leave;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class LeavePolicyTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var policy = LeavePolicy.Create(Guid.NewGuid(), "Earned", "Earned leave", 15, 5);

        Assert.Equal("Earned", policy.Code);
        Assert.Equal(15, policy.AnnualDays);
        Assert.Equal(5, policy.CarryForwardLimit);
        Assert.True(policy.IsActive);
    }

    [Fact]
    public void Create_WithNoCarryForwardLimit_DefaultsToZero()
    {
        var policy = LeavePolicy.Create(Guid.NewGuid(), "Casual", "Casual leave", 12);

        Assert.Equal(0, policy.CarryForwardLimit);
    }

    [Fact]
    public void Create_WithNegativeCarryForwardLimit_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => LeavePolicy.Create(Guid.NewGuid(), "Casual", "Casual leave", 12, -1));

    [Fact]
    public void Update_ChangesCarryForwardLimit()
    {
        var policy = LeavePolicy.Create(Guid.NewGuid(), "Earned", "Earned leave", 15, 0);

        policy.Update("Earned leave", 15, 10);

        Assert.Equal(10, policy.CarryForwardLimit);
    }

    [Fact]
    public void Update_WithNegativeCarryForwardLimit_ThrowsDomainException()
    {
        var policy = LeavePolicy.Create(Guid.NewGuid(), "Earned", "Earned leave", 15, 0);

        Assert.Throws<DomainException>(() => policy.Update("Earned leave", 15, -1));
    }
}
