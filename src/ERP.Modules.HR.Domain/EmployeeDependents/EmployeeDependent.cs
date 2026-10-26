using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.EmployeeDependents;

public class EmployeeDependent : Entity
{
    public Guid EmployeeId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Relationship { get; private set; } = null!;
    public DateOnly? DateOfBirth { get; private set; }
    public string? Gender { get; private set; }

    private EmployeeDependent() { }

    public static EmployeeDependent Add(
        Guid tenantId, Guid employeeId, string name, string relationship, DateOnly? dateOfBirth, string? gender)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Dependent name is required.");
        if (string.IsNullOrWhiteSpace(relationship))
            throw new DomainException("Relationship is required.");

        return new EmployeeDependent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EmployeeId = employeeId,
            Name = name,
            Relationship = relationship,
            DateOfBirth = dateOfBirth,
            Gender = gender
        };
    }

    public void Update(string name, string relationship, DateOnly? dateOfBirth, string? gender)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Dependent name is required.");
        if (string.IsNullOrWhiteSpace(relationship))
            throw new DomainException("Relationship is required.");

        Name = name;
        Relationship = relationship;
        DateOfBirth = dateOfBirth;
        Gender = gender;
    }
}
