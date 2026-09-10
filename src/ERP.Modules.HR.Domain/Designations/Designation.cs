using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Designations;

// Same reasoning as Department (see ERP.Modules.HR.Domain.Departments.Department):
// a real, admin-managed record rather than a free-text field on Employee.
public class Designation : Entity
{
    public string Name { get; private set; } = null!;

    private Designation()
    {
        // EF Core
    }

    public static Designation Create(Guid tenantId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Designation name is required.");

        return new Designation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name
        };
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Designation name is required.");

        Name = name;
    }
}
