using ERP.BuildingBlocks.Domain;
using ERP.Modules.HR.Domain.Employees;
using Xunit;

namespace ERP.Modules.HR.Domain.Tests;

public class EmployeeTests
{
    [Fact]
    public void Create_WithValidData_SetsActiveStatus()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Equal(EmployeeStatus.Active, employee.Status);
        Assert.Equal("asha.rao@example.com", employee.Email);
    }

    [Fact]
    public void Create_WithEmptyEmail_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "", new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public void Create_WithEmptyEmployeeCode_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Employee.Create(Guid.NewGuid(), "", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public void Offboard_WhenActive_SetsOffboardedStatus()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        employee.Offboard();

        Assert.Equal(EmployeeStatus.Offboarded, employee.Status);
    }

    [Fact]
    public void Offboard_WhenAlreadyOffboarded_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        employee.Offboard();

        Assert.Throws<DomainException>(() => employee.Offboard());
    }

    [Fact]
    public void Offboard_WhenActive_RaisesEmployeeOffboardedEvent()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        employee.Offboard();

        var domainEvent = Assert.Single(employee.DomainEvents);
        var offboarded = Assert.IsType<EmployeeOffboardedEvent>(domainEvent);
        Assert.Equal(employee.Id, offboarded.EmployeeId);
        Assert.Equal(employee.TenantId, offboarded.TenantId);
        Assert.Null(offboarded.UserId);
    }

    [Fact]
    public void Offboard_WhenLinkedToAUser_RaisesEventCarryingThatUserId()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var userId = Guid.NewGuid();
        employee.LinkUser(userId);

        employee.Offboard();

        var offboarded = Assert.IsType<EmployeeOffboardedEvent>(Assert.Single(employee.DomainEvents));
        Assert.Equal(userId, offboarded.UserId);
    }

    [Fact]
    public void LinkUser_WhenUnlinked_SetsUserId()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var userId = Guid.NewGuid();

        employee.LinkUser(userId);

        Assert.Equal(userId, employee.UserId);
    }

    [Fact]
    public void LinkUser_CalledAgainWithSameUserId_IsIdempotent()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var userId = Guid.NewGuid();
        employee.LinkUser(userId);

        employee.LinkUser(userId);

        Assert.Equal(userId, employee.UserId);
    }

    [Fact]
    public void LinkUser_WhenAlreadyLinkedToDifferentUser_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        employee.LinkUser(Guid.NewGuid());

        Assert.Throws<DomainException>(() => employee.LinkUser(Guid.NewGuid()));
    }

    [Fact]
    public void Update_WithValidData_UpdatesFields()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var departmentId = Guid.NewGuid();
        var designationId = Guid.NewGuid();

        employee.Update("Asha", "Roy", "asha.roy@example.com", new DateOnly(2026, 1, 16), departmentId, designationId, null, null);

        Assert.Equal("Roy", employee.LastName);
        Assert.Equal("asha.roy@example.com", employee.Email);
        Assert.Equal(departmentId, employee.DepartmentId);
        Assert.Equal(designationId, employee.DesignationId);
    }

    [Fact]
    public void Update_WithEmptyEmail_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Throws<DomainException>(() =>
            employee.Update("Asha", "Rao", "", new DateOnly(2026, 1, 15), null, null, null, null));
    }

    [Fact]
    public void Update_WithSelfAsManager_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Throws<DomainException>(() =>
            employee.Update("Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15), null, null, null, employee.Id));
    }

    [Fact]
    public void UpdatePersonalDetails_WithValidData_UpdatesFields()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        employee.UpdatePersonalDetails(
            new DateOnly(1995, 4, 12), Gender.Female, MaritalStatus.Single, "O+",
            "+91-9000000000", "asha.personal@example.com", "221B Baker Street",
            "Raj Rao", "Father", "+91-9000000001", "NID-123", "ABCDE1234F", "Karnataka",
            "000123456789", "hdfc0000123", "Asha Rao");

        Assert.Equal(new DateOnly(1995, 4, 12), employee.DateOfBirth);
        Assert.Equal(Gender.Female, employee.Gender);
        Assert.Equal(MaritalStatus.Single, employee.MaritalStatus);
        Assert.Equal("O+", employee.BloodGroup);
        Assert.Equal("Raj Rao", employee.EmergencyContactName);
        Assert.Equal("NID-123", employee.NationalId);
        Assert.Equal("ABCDE1234F", employee.Pan);
        Assert.Equal("Karnataka", employee.State);
        Assert.Equal("000123456789", employee.BankAccountNumber);
        Assert.Equal("HDFC0000123", employee.BankIfscCode);
        Assert.Equal("Asha Rao", employee.BankAccountHolderName);
    }

    [Fact]
    public void UpdatePersonalDetails_WithLowercasePan_NormalizesToUppercase()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        employee.UpdatePersonalDetails(null, null, null, null, null, null, null, null, null, null, null, "abcde1234f", null, null, null, null);

        Assert.Equal("ABCDE1234F", employee.Pan);
    }

    [Fact]
    public void UpdatePersonalDetails_WithMalformedPan_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Throws<DomainException>(() =>
            employee.UpdatePersonalDetails(null, null, null, null, null, null, null, null, null, null, null, "not-a-pan", null, null, null, null));
    }

    [Fact]
    public void UpdatePersonalDetails_WithMalformedIfsc_ThrowsDomainException()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));

        Assert.Throws<DomainException>(() =>
            employee.UpdatePersonalDetails(null, null, null, null, null, null, null, null, null, null, null, null, null, null, "not-an-ifsc", null));
    }

    [Fact]
    public void UpdatePersonalDetails_WithAllNulls_ClearsFields()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        employee.UpdatePersonalDetails(
            new DateOnly(1995, 4, 12), Gender.Female, MaritalStatus.Single, "O+",
            "+91-9000000000", "asha.personal@example.com", "221B Baker Street",
            "Raj Rao", "Father", "+91-9000000001", "NID-123", "ABCDE1234F", "Karnataka",
            "000123456789", "HDFC0000123", "Asha Rao");

        employee.UpdatePersonalDetails(null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null);

        Assert.Null(employee.DateOfBirth);
        Assert.Null(employee.Gender);
        Assert.Null(employee.NationalId);
        Assert.Null(employee.State);
        Assert.Null(employee.BankAccountNumber);
        Assert.Null(employee.BankIfscCode);
        Assert.Null(employee.BankAccountHolderName);
    }

    [Fact]
    public void AssignShift_SetsShiftId()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        var shiftId = Guid.NewGuid();

        employee.AssignShift(shiftId);

        Assert.Equal(shiftId, employee.ShiftId);
    }

    [Fact]
    public void AssignShift_WithNull_ClearsShiftId()
    {
        var employee = Employee.Create(Guid.NewGuid(), "EMP-0001", "Asha", "Rao", "asha.rao@example.com", new DateOnly(2026, 1, 15));
        employee.AssignShift(Guid.NewGuid());

        employee.AssignShift(null);

        Assert.Null(employee.ShiftId);
    }
}
