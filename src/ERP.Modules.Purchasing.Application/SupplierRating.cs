using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class SupplierRating : Entity
{
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public Guid? GrnId { get; private set; }
    public string GrnNumber { get; private set; } = null!;
    public int Score { get; private set; } // 1–5
    public string? Comment { get; private set; }
    public DateTime RatedAt { get; private set; }

    private SupplierRating() { }

    public static SupplierRating Create(Guid tenantId, Guid supplierId, string supplierName, Guid? grnId, string grnNumber, int score, string? comment)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            SupplierId = supplierId, SupplierName = supplierName,
            GrnId = grnId, GrnNumber = grnNumber,
            Score = Math.Clamp(score, 1, 5),
            Comment = comment?.Trim(),
            RatedAt = DateTime.UtcNow,
        };
}
