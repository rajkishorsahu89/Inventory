using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class StockMovement : Entity
{
    public Guid ProductId { get; private set; }
    public string MovementType { get; private set; } = null!;
    public int Quantity { get; private set; }
    public int BalanceAfter { get; private set; }
    public string? Reference { get; private set; }
    public string? Warehouse { get; private set; }
    public string? CreatedBy { get; private set; }
    public string? Note { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private StockMovement() { }

    public static StockMovement Create(Guid tenantId, Guid productId, string movementType, int quantity, int balanceAfter, string? reference, string? warehouse, string? createdBy, string? note)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = productId,
            MovementType = movementType,
            Quantity = quantity,
            BalanceAfter = balanceAfter,
            Reference = reference?.Trim(),
            Warehouse = warehouse?.Trim(),
            CreatedBy = createdBy,
            Note = note?.Trim(),
            OccurredAt = DateTime.UtcNow,
        };
}
