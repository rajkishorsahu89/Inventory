using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class SupplierInvoice : Entity
{
    public Guid PoId { get; private set; }
    public string PoNumber { get; private set; } = null!;
    public Guid SupplierId { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public string InvoiceNumber { get; private set; } = null!;
    public DateTime InvoiceDate { get; private set; }
    public DateTime? DueDate { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal AmountPaid { get; private set; }
    public string Status { get; private set; } = "Unpaid";
    public string? Notes { get; private set; }
    public string? PaymentTerms { get; private set; }
    public string? AttachmentKey { get; private set; }
    public string? AttachmentFileName { get; private set; }

    private SupplierInvoice() { }

    public static SupplierInvoice Create(Guid tenantId, Guid poId, string poNumber, Guid supplierId, string supplierName,
        string invoiceNumber, DateTime invoiceDate, DateTime? dueDate, decimal totalAmount, string? notes, string? paymentTerms = null)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, PoId = poId, PoNumber = poNumber.Trim(),
            SupplierId = supplierId, SupplierName = supplierName.Trim(), InvoiceNumber = invoiceNumber.Trim(),
            InvoiceDate = invoiceDate, DueDate = dueDate, TotalAmount = totalAmount,
            AmountPaid = 0, Status = "Unpaid", Notes = notes?.Trim(), PaymentTerms = paymentTerms?.Trim(),
        };

    public void SetAttachment(string storageKey, string fileName)
    {
        AttachmentKey = storageKey;
        AttachmentFileName = fileName.Trim();
    }

    public void RecordPayment(decimal amount)
    {
        AmountPaid = Math.Min(AmountPaid + amount, TotalAmount);
        Status = AmountPaid >= TotalAmount ? "Paid" : "PartiallyPaid";
    }
}
