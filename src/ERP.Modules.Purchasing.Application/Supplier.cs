using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class Supplier : Entity
{
    public string Name { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? ContactPerson { get; private set; }
    public string? Address { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public double? AverageRating { get; private set; }
    public int RatingCount { get; private set; }

    private Supplier() { }

    public static Supplier Create(Guid tenantId, string name, string? email, string? phone, string? contactPerson, string? address)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Name = name.Trim(),
            Email = email?.Trim(), Phone = phone?.Trim(), ContactPerson = contactPerson?.Trim(),
            Address = address?.Trim(), IsActive = true, CreatedAt = DateTime.UtcNow,
        };

    public void Update(string name, string? email, string? phone, string? contactPerson, string? address)
    {
        Name = name.Trim(); Email = email?.Trim(); Phone = phone?.Trim(); ContactPerson = contactPerson?.Trim();
        Address = address?.Trim();
    }

    public void UpdateRating(double averageRating, int ratingCount)
    {
        AverageRating = averageRating;
        RatingCount = ratingCount;
    }
}
