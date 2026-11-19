using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class BinLocation : Entity
{
    public Guid WarehouseId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }

    private BinLocation() { }

    public static BinLocation Create(Guid tenantId, Guid warehouseId, string code, string name, string? description)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, WarehouseId = warehouseId,
            Code = code.Trim().ToUpperInvariant(), Name = name.Trim(),
            Description = description?.Trim(), IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(string code, string name, string? description)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = description?.Trim();
    }

    public void SetActive(bool active) => IsActive = active;
}
