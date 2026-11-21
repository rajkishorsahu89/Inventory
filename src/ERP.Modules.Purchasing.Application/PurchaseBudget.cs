using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class PurchaseBudget : Entity
{
    public int Year { get; private set; }
    public int Month { get; private set; } // 1–12
    public decimal BudgetAmount { get; private set; }
    public string? Notes { get; private set; }

    private PurchaseBudget() { }

    public static PurchaseBudget Create(Guid tenantId, int year, int month, decimal amount, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            Year = year, Month = month,
            BudgetAmount = amount, Notes = notes?.Trim(),
        };

    public void Update(decimal amount, string? notes) { BudgetAmount = amount; Notes = notes?.Trim(); }
}
