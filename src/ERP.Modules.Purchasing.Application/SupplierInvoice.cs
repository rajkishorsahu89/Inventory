using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class SupplierInvoice : Entity
{
    public Guid PoId { get; private set; }
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public string InvoiceNumber { get; private set; } = null!;
    public DateTime InvoiceDate { get; private set; }
    public DateTime? DueDate { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal AmountPaid { get; private set; }
    public string Status { get; private set; } = "Unpaid";
    public string? Notes { get; private set; }

    private SupplierInvoice() { }

    public static SupplierInvoice Create(Guid tenantId, Guid poId, Guid supplierId, string supplierName,
        string invoiceNumber, DateTime invoiceDate, DateTime? dueDate, decimal totalAmount, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, PoId = poId, SupplierId = supplierId,
            SupplierName = supplierName.Trim(), InvoiceNumber = invoiceNumber.Trim(),
            InvoiceDate = invoiceDate, DueDate = dueDate, TotalAmount = totalAmount,
            AmountPaid = 0, Status = "Unpaid", Notes = notes?.Trim(),
        };

    public void RecordPayment(decimal amount)
    {
        AmountPaid = Math.Min(AmountPaid + amount, TotalAmount);
        Status = AmountPaid >= TotalAmount ? "Paid" : "PartiallyPaid";
    }
}
