using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class SupplierPaymentSchedule : Entity
{
    public Guid? InvoiceId { get; private set; }
    public string InvoiceNumber { get; private set; } = null!;
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public DateTime ScheduledDate { get; private set; }
    public decimal Amount { get; private set; }
    public string Status { get; private set; } = "Scheduled"; // Scheduled, Paid, Cancelled
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private SupplierPaymentSchedule() { }

    public static SupplierPaymentSchedule Create(Guid tenantId, Guid? invoiceId, string invoiceNumber,
        Guid supplierId, string supplierName, DateTime scheduledDate, decimal amount, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            InvoiceId = invoiceId, InvoiceNumber = invoiceNumber,
            SupplierId = supplierId, SupplierName = supplierName,
            ScheduledDate = scheduledDate, Amount = amount,
            Notes = notes?.Trim(), CreatedAt = DateTime.UtcNow,
        };

    public void MarkPaid() { if (Status == "Scheduled") Status = "Paid"; }
    public void Cancel() { if (Status == "Scheduled") Status = "Cancelled"; }
}
