using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Branches;

// Same reasoning as Department/Designation: a real, admin-managed record rather
// than a free-text field on Employee.
public class Branch : Entity
{
    public string Name { get; private set; } = null!;
    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }

    private Branch()
    {
        // EF Core
    }

    public static Branch Create(Guid tenantId, string name, double? latitude = null, double? longitude = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Branch name is required.");

        return new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            Latitude = latitude,
            Longitude = longitude,
        };
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Branch name is required.");

        Name = name;
    }

    public void SetLocation(double? latitude, double? longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }
}
