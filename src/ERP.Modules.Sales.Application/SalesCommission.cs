using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class SalesCommission : Entity
{
    public string SalesPerson { get; private set; } = null!;
    public DateTime PeriodFrom { get; private set; }
    public DateTime PeriodTo { get; private set; }
    public decimal TotalSales { get; private set; }
    public decimal CommissionRate { get; private set; }
    public decimal CommissionAmount { get; private set; }
    public string Status { get; private set; } = "Draft";
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SalesCommission() { }

    public static SalesCommission Create(Guid tenantId, string salesPerson, DateTime periodFrom, DateTime periodTo,
        decimal totalSales, decimal commissionRate, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SalesPerson = salesPerson,
            PeriodFrom = periodFrom, PeriodTo = periodTo, TotalSales = totalSales,
            CommissionRate = commissionRate, CommissionAmount = Math.Round(totalSales * commissionRate / 100, 2),
            Notes = notes, CreatedAt = DateTime.UtcNow,
        };

    public void Approve() { if (Status == "Draft") Status = "Approved"; }
    public void MarkPaid() { if (Status == "Approved") Status = "Paid"; }
}
