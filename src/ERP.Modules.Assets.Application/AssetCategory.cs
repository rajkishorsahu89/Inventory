using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Assets.Application;

public class AssetCategory : Entity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AssetCategory() { }

    public static AssetCategory Create(Guid tenantId, string name, string? description)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Description = description?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(string name, string? description)
    {
        Name = name.Trim();
        Description = description?.Trim();
    }
}
