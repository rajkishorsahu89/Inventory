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
}
