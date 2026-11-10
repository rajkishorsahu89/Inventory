using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Inventory.Application;

public class StockTransferLine
{
    public Guid Id { get; private set; }
    public Guid TransferId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = null!;
    public int Qty { get; private set; }

    private StockTransferLine() { }

    public static StockTransferLine Create(Guid transferId, Guid productId, string productName, int qty)
        => new() { Id = Guid.NewGuid(), TransferId = transferId, ProductId = productId, ProductName = productName.Trim(), Qty = qty };
}

public class StockTransfer : Entity
{
    public Guid ProductId { get; private set; }   // kept for legacy single-line transfers
    public string ProductName { get; private set; } = null!;
    public string FromLocation { get; private set; } = null!;
    public string ToLocation { get; private set; } = null!;
    public int Qty { get; private set; }           // kept for legacy single-line transfers
    public string Status { get; private set; } = "Pending"; // Pending / Completed / Cancelled
    public DateTime TransferDate { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<StockTransferLine> _lines = [];
    public IReadOnlyList<StockTransferLine> Lines => _lines.AsReadOnly();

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

    public static StockTransfer CreateWithLines(Guid tenantId, string fromLocation, string toLocation,
        string? notes, IEnumerable<(Guid ProductId, string ProductName, int Qty)> lines)
    {
        var transfer = new StockTransfer
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            ProductId = Guid.Empty, ProductName = string.Empty,
            FromLocation = fromLocation.Trim(), ToLocation = toLocation.Trim(),
            Qty = 0, Notes = notes?.Trim(),
            TransferDate = DateTime.UtcNow, CreatedAt = DateTime.UtcNow,
        };
        foreach (var (pid, pname, qty) in lines)
            transfer._lines.Add(StockTransferLine.Create(transfer.Id, pid, pname, qty));
        return transfer;
    }

    public void Complete() => Status = "Completed";
    public void Cancel() => Status = "Cancelled";
}
