using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class LandedCost : Entity
{
    public Guid PoId { get; private set; }
    public string PoNumber { get; private set; } = string.Empty;
    public string CostType { get; private set; } = string.Empty; // Freight, Customs, Insurance, Other
    public decimal Amount { get; private set; }
    public string AllocationMethod { get; private set; } = "ByValue"; // ByValue | ByQty
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private LandedCost() { }

    public static LandedCost Create(Guid tenantId, Guid poId, string poNumber, string costType, decimal amount, string allocationMethod, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, PoId = poId, PoNumber = poNumber.Trim(),
            CostType = costType.Trim(), Amount = amount, AllocationMethod = allocationMethod, Notes = notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(string costType, decimal amount, string allocationMethod, string? notes)
    {
        CostType = costType.Trim();
        Amount = amount;
        AllocationMethod = allocationMethod;
        Notes = notes?.Trim();
    }
}
