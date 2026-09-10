using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Departments;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class DepartmentTests
{
    [Fact]
    public void Create_WithValidName_SetsName()
    {
        var department = Department.Create(Guid.NewGuid(), "Engineering");

        Assert.Equal("Engineering", department.Name);
    }

    [Fact]
    public void Create_WithEmptyName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Department.Create(Guid.NewGuid(), ""));

    [Fact]
    public void Rename_WithValidName_UpdatesName()
    {
        var department = Department.Create(Guid.NewGuid(), "Engineering");

        department.Rename("Product");

        Assert.Equal("Product", department.Name);
    }

    [Fact]
    public void Rename_WithEmptyName_ThrowsDomainException()
    {
        var department = Department.Create(Guid.NewGuid(), "Engineering");

        Assert.Throws<DomainException>(() => department.Rename(""));
    }
}
