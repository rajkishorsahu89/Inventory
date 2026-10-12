using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class StockTransfer : Entity
{
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public string FromLocation { get; private set; } = null!;
    public string ToLocation { get; private set; } = null!;
    public int Qty { get; private set; }
    public string Status { get; private set; } = "Pending"; // Pending / Completed / Cancelled
    public DateTime TransferDate { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private StockTransfer() { }

    public static StockTransfer Create(Guid tenantId, Guid productId, string productName,
        string fromLocation, string toLocation, int qty, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId,
            ProductName = productName, FromLocation = fromLocation.Trim(),
            ToLocation = toLocation.Trim(), Qty = qty, Notes = notes?.Trim(),
            TransferDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow,
        };

    public void Complete() => Status = "Completed";
    public void Cancel() => Status = "Cancelled";
}
