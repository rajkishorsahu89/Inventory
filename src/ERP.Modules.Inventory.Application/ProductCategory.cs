using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class ProductCategory : Entity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? Color { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ProductCategory() { }

    public static ProductCategory Create(Guid tenantId, string name, string? description, string? color, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Name is required.");
        return new ProductCategory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Description = description?.Trim(),
            Color = color?.Trim(),
            SortOrder = sortOrder,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public void Update(string name, string? description, string? color, int sortOrder)
    {
        Name = name.Trim();
        Description = description?.Trim();
        Color = color?.Trim();
        SortOrder = sortOrder;
    }

    public void SetActive(bool active) => IsActive = active;
}
