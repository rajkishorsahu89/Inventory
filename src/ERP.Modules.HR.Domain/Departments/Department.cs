using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Departments;

// A real, admin-managed record rather than a free-text field on Employee — so
// "Engineering" is one canonical thing, not whatever string happened to get typed
// into a text box each time.
public class Department : Entity
{
    public string Name { get; private set; } = null!;

    private Department()
    {
        // EF Core
    }

    public static Department Create(Guid tenantId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Department name is required.");

        return new Department
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name
        };
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Department name is required.");

        Name = name;
    }
}
