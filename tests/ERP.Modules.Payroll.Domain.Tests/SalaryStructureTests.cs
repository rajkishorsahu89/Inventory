using ERP.BuildingBlocks.Domain;
using ERP.Modules.Payroll.Domain.SalaryStructures;
using Xunit;

namespace ERP.Modules.Payroll.Domain.Tests;

public class SalaryStructureTests
{
    [Fact]
    public void Create_WithValidComponents_ComputesGross()
    {
        var structure = SalaryStructure.Create(Guid.NewGuid(), Guid.NewGuid(), 20000m, 8000m, 2000m, new DateOnly(2026, 1, 1));

        Assert.Equal(30000m, structure.Gross);
    }

    [Fact]
    public void Create_WithZeroBasic_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            SalaryStructure.Create(Guid.NewGuid(), Guid.NewGuid(), 0m, 8000m, 2000m, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void Create_WithNegativeHra_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            SalaryStructure.Create(Guid.NewGuid(), Guid.NewGuid(), 20000m, -1m, 2000m, new DateOnly(2026, 1, 1)));
    }
}
