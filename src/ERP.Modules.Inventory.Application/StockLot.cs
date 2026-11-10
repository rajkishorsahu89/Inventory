namespace ERP.Modules.Inventory.Application;

public class StockLot
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string LotNumber { get; private set; } = string.Empty;
    public string? SerialNumber { get; private set; }
    public int Qty { get; private set; }
    public int RemainingQty { get; private set; }
    public DateTime? ExpiryDate { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private StockLot() { }

    public static StockLot Create(Guid tenantId, Guid productId, string productName, string lotNumber, string? serialNumber, int qty, DateTime? expiryDate)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            ProductId = productId, ProductName = productName.Trim(),
            LotNumber = lotNumber.Trim(), SerialNumber = serialNumber?.Trim(),
            Qty = qty, RemainingQty = qty, ExpiryDate = expiryDate,
            CreatedAt = DateTime.UtcNow,
        };

    public void Consume(int qty)
    {
        if (qty > RemainingQty) throw new InvalidOperationException("Insufficient remaining qty in lot.");
        RemainingQty -= qty;
    }
}
