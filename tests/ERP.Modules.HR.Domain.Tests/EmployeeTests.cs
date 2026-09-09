using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class EmployeeTests
{
    [Fact]
    public void Create_WithValidData_SetsActiveStatus()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Equal(EmployeeStatus.Active, employee.Status);
        Assert.Equal("asha.rao@example.com", employee.Email);
    }

    [Fact]
    public void Create_WithEmptyEmail_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Employee.Create(Guid.NewGuid(), "Asha", "Rao", "", new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public void Offboard_WhenActive_SetsOffboardedStatus()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        employee.Offboard();

        Assert.Equal(EmployeeStatus.Offboarded, employee.Status);
    }

    [Fact]
    public void Offboard_WhenAlreadyOffboarded_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        employee.Offboard();

        Assert.Throws<DomainException>(() => employee.Offboard());
    }

    [Fact]
    public void LinkUser_WhenUnlinked_SetsUserId()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var userId = Guid.NewGuid();

        employee.LinkUser(userId);

        Assert.Equal(userId, employee.UserId);
    }

    [Fact]
    public void LinkUser_CalledAgainWithSameUserId_IsIdempotent()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var userId = Guid.NewGuid();
        employee.LinkUser(userId);

        employee.LinkUser(userId);

        Assert.Equal(userId, employee.UserId);
    }

    [Fact]
    public void LinkUser_WhenAlreadyLinkedToDifferentUser_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        employee.LinkUser(Guid.NewGuid());

        Assert.Throws<DomainException>(() => employee.LinkUser(Guid.NewGuid()));
    }
}
