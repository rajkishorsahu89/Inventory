using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.EmployeeCases;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class EmployeeCaseTests
{
    private static EmployeeCase CreateCase()
        => EmployeeCase.Create(
            Guid.NewGuid(), Guid.NewGuid(), EmployeeCaseType.WrittenWarning, "Repeated late arrivals.", null, Guid.NewGuid());

    [Fact]
    public void Create_WithValidData_StartsOpen()
    {
        var employeeCase = CreateCase();

        Assert.Equal(EmployeeCaseStatus.Open, employeeCase.Status);
        Assert.Null(employeeCase.ResolvedAt);
    }

    [Fact]
    public void Create_WithBlankDescription_ThrowsDomainException()
        => Assert.Throws<DomainException>(() =>
            EmployeeCase.Create(Guid.NewGuid(), Guid.NewGuid(), EmployeeCaseType.Grievance, " ", "Manager X", Guid.NewGuid()));

    [Fact]
    public void Resolve_WhenOpen_SetsResolvedStatus()
    {
        var employeeCase = CreateCase();
        var resolverId = Guid.NewGuid();

        employeeCase.Resolve(resolverId, "Verbal counseling given; issue addressed.");

        Assert.Equal(EmployeeCaseStatus.Resolved, employeeCase.Status);
        Assert.Equal(resolverId, employeeCase.ResolvedByUserId);
        Assert.NotNull(employeeCase.ResolvedAt);
    }

    [Fact]
    public void Dismiss_WhenOpen_SetsDismissedStatus()
    {
        var employeeCase = CreateCase();

        employeeCase.Dismiss(Guid.NewGuid(), "Not substantiated after investigation.");

        Assert.Equal(EmployeeCaseStatus.Dismissed, employeeCase.Status);
    }

    [Fact]
    public void Resolve_WithBlankNotes_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => CreateCase().Resolve(Guid.NewGuid(), " "));

    [Fact]
    public void Resolve_WhenAlreadyClosed_ThrowsDomainException()
    {
        var employeeCase = CreateCase();
        employeeCase.Resolve(Guid.NewGuid(), "Addressed.");

        Assert.Throws<DomainException>(() => employeeCase.Resolve(Guid.NewGuid(), "Addressed again."));
    }
}
