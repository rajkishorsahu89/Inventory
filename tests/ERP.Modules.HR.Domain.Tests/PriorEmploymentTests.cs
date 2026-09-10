using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.PriorEmployments;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class PriorEmploymentTests
{
    [Fact]
    public void Add_WithValidData_SetsFields()
    {
        var employeeId = Guid.NewGuid();

        var entry = PriorEmployment.Add(
            Guid.NewGuid(), employeeId, "Acme Corp", "Software Engineer", new DateOnly(2020, 1, 1), new DateOnly(2025, 12, 31));

        Assert.Equal("Acme Corp", entry.CompanyName);
        Assert.Equal("Software Engineer", entry.JobTitle);
        Assert.Equal(new DateOnly(2025, 12, 31), entry.EndDate);
    }

    [Fact]
    public void Add_WithEmptyCompanyName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            PriorEmployment.Add(Guid.NewGuid(), Guid.NewGuid(), "", "Engineer", new DateOnly(2020, 1, 1), null));

    [Fact]
    public void Add_WithEndDateBeforeStartDate_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            PriorEmployment.Add(Guid.NewGuid(), Guid.NewGuid(), "Acme", "Engineer", new DateOnly(2020, 1, 1), new DateOnly(2019, 1, 1)));
}
