using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Designations;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class DesignationTests
{
    [Fact]
    public void Create_WithValidName_SetsName()
    {
        var designation = Designation.Create(Guid.NewGuid(), "Software Engineer");

        Assert.Equal("Software Engineer", designation.Name);
    }

    [Fact]
    public void Create_WithEmptyName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Designation.Create(Guid.NewGuid(), ""));
}
