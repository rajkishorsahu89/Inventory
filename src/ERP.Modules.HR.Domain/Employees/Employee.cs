using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Employees;

public class Employee : Entity
{
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public DateOnly DateOfJoining { get; private set; }
    public EmployeeStatus Status { get; private set; }

    private Employee()
    {
        // EF Core
    }

    public static Employee Create(
        Guid tenantId,
        string firstName,
        string lastName,
        string email,
        DateOnly dateOfJoining)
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
            Status = EmployeeStatus.Active
        };
    }

    public void Offboard()
    {
        if (Status == EmployeeStatus.Offboarded)
            throw new DomainException("Employee is already offboarded.");

        Status = EmployeeStatus.Offboarded;
    }
}
