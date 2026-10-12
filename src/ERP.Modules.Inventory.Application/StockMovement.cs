using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class StockMovement : Entity
{
    public Guid ProductId { get; private set; }
    public string MovementType { get; private set; } = null!; // In | Out | Adjustment
    public int Quantity { get; private set; }
    public string? Note { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private StockMovement() { }

    public static StockMovement Create(Guid tenantId, Guid productId, string movementType, int quantity, string? note)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = productId,
            MovementType = movementType,
            Quantity = quantity,
            Note = note?.Trim(),
            OccurredAt = DateTime.UtcNow,
        };
}
