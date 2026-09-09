using ERP.BuildingBlocks.Domain;
using ERP.Platform.Subscriptions;
using Xunit;

namespace ERP.Platform.Tests;

public class PlanCatalogTests
{
    [Fact]
    public void Get_WithKnownPlanCode_ReturnsDefinition()
    {
        var plan = PlanCatalog.Get("HRMS_ENTERPRISE");

        Assert.Contains("HR", plan.ModuleCodes);
    }

    [Fact]
    public void Get_WithUnknownPlanCode_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => PlanCatalog.Get("NOT_A_REAL_PLAN"));
    }
}
