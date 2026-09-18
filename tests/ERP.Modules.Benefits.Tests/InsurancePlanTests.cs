using ERP.BuildingBlocks.Domain;
using ERP.Modules.Benefits.Domain.InsurancePlans;
using Xunit;

namespace ERP.Modules.Benefits.Tests;

public class InsurancePlanTests
{
    private static InsurancePlan CreatePlan()
        => InsurancePlan.Create(Guid.NewGuid(), "Group Health - Basic", "Star Health", InsurancePlanType.Health, 500000m, 800m);

    [Fact]
    public void Create_WithValidData_IsActive()
    {
        var plan = CreatePlan();

        Assert.True(plan.IsActive);
        Assert.Equal("Group Health - Basic", plan.Name);
    }

    [Fact]
    public void Create_WithEmptyName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => InsurancePlan.Create(Guid.NewGuid(), "", "Star Health", InsurancePlanType.Health, 500000m, 800m));

    [Fact]
    public void Create_WithNegativeCoverage_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => InsurancePlan.Create(Guid.NewGuid(), "Plan", "Star Health", InsurancePlanType.Health, -1m, 800m));

    [Fact]
    public void Deactivate_WhenActive_SetsInactive()
    {
        var plan = CreatePlan();

        plan.Deactivate();

        Assert.False(plan.IsActive);
    }

    [Fact]
    public void Deactivate_WhenAlreadyInactive_ThrowsDomainException()
    {
        var plan = CreatePlan();
        plan.Deactivate();

        Assert.Throws<DomainException>(() => plan.Deactivate());
    }

    [Fact]
    public void Activate_WhenInactive_SetsActive()
    {
        var plan = CreatePlan();
        plan.Deactivate();

        plan.Activate();

        Assert.True(plan.IsActive);
    }
}
