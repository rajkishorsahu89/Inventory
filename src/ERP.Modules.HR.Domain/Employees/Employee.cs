using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Employees;

public class Employee : Entity
{
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public DateOnly DateOfJoining { get; private set; }
    public EmployeeStatus Status { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? DesignationId { get; private set; }

    // DepartmentId, DesignationId and ManagerId are all plain references (another
    // aggregate's Id, same tenant), not navigation properties — consistent with how
    // other aggregates in this module point at each other (e.g.
    // LeaveRequest.EmployeeId). None are required: not every org needs
    // department/title/reporting-line structure modelled on day one.
    public Guid? ManagerId { get; private set; }

    // Links this record to the platform User who can log in as this employee for
    // Employee Self Service (§9 Phase 1 / ESS). Null until an admin links an
    // account — an Employee can exist in HR before the person ever logs in.
    public Guid? UserId { get; private set; }

    private Employee()
    {
        // EF Core
    }

    public static Employee Create(
        Guid tenantId,
        string firstName,
        string lastName,
        string email,
        DateOnly dateOfJoining,
        Guid? departmentId = null,
        Guid? designationId = null,
        Guid? managerId = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Employee email is required.");

        return new Employee
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            DateOfJoining = dateOfJoining,
            Status = EmployeeStatus.Active,
            DepartmentId = departmentId,
            DesignationId = designationId,
            ManagerId = managerId
        };
    }

    public void Update(string firstName, string lastName, string email, DateOnly dateOfJoining, Guid? departmentId, Guid? designationId, Guid? managerId)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Employee email is required.");
        if (managerId == Id)
            throw new DomainException("An employee cannot be their own manager.");

        FirstName = firstName;
        LastName = lastName;
        Email = email;
        DateOfJoining = dateOfJoining;
        DepartmentId = departmentId;
        DesignationId = designationId;
        ManagerId = managerId;
    }

    public void Offboard()
    {
        if (Status == EmployeeStatus.Offboarded)
            throw new DomainException("Employee is already offboarded.");

        Status = EmployeeStatus.Offboarded;
    }

    public void LinkUser(Guid userId)
    {
        if (UserId is not null && UserId != userId)
            throw new DomainException("This employee is already linked to a different user account.");

        UserId = userId;
    }
}
