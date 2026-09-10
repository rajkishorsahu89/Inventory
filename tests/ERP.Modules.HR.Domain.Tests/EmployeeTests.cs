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

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var departmentId = Guid.NewGuid();
        var designationId = Guid.NewGuid();

        employee.Update("Asha", "Roy", "asha.roy@example.com", new DateOnly(2026, 1, 16), departmentId, designationId, null);

        Assert.Equal("Roy", employee.LastName);
        Assert.Equal("asha.roy@example.com", employee.Email);
        Assert.Equal(departmentId, employee.DepartmentId);
        Assert.Equal(designationId, employee.DesignationId);
    }

    [Fact]
    public void Update_WithEmptyEmail_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Throws<DomainException>(() =>
            employee.Update("Asha", "Rao", "", new DateOnly(2026, 1, 15), null, null, null));
    }

    [Fact]
    public void Update_WithSelfAsManager_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Throws<DomainException>(() =>
            employee.Update("Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15), null, null, employee.Id));
    }
}
