using ERP.Platform.Authorization;
using Xunit;

namespace ERP.Platform.Tests;

public class PermissionCatalogTests
{
    [Fact]
    public void All_ContainsKnownPermissionCode()
    {
        Assert.Contains("Employee.View", PermissionCatalog.All);
    }

    [Fact]
    public void All_HasNoDuplicates()
    {
        Assert.Equal(PermissionCatalog.All.Count, PermissionCatalog.All.Distinct().Count());
    }

    [Fact]
    public void GroupOf_ReturnsPartBeforeDot()
    {
        Assert.Equal("Employee", PermissionCatalog.GroupOf("Employee.Create"));
    }
}
