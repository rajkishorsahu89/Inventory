using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Branches;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class BranchTests
{
    [Fact]
    public void Create_WithValidName_SetsName()
    {
        var branch = Branch.Create(Guid.NewGuid(), "Bengaluru");

        Assert.Equal("Bengaluru", branch.Name);
    }

    [Fact]
    public void Create_WithEmptyName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => Branch.Create(Guid.NewGuid(), ""));

    [Fact]
    public void Rename_WithValidName_UpdatesName()
    {
        var branch = Branch.Create(Guid.NewGuid(), "Bengaluru");

        branch.Rename("Mumbai");

        Assert.Equal("Mumbai", branch.Name);
    }

    [Fact]
    public void Rename_WithEmptyName_ThrowsDomainException()
    {
        var branch = Branch.Create(Guid.NewGuid(), "Bengaluru");

        Assert.Throws<DomainException>(() => branch.Rename(""));
    }
}
