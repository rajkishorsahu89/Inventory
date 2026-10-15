using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class DebitNote : Entity
{
    public string DebitNoteNumber { get; private set; } = null!;
    public Guid? InvoiceId { get; private set; }
    public string? InvoiceNumber { get; private set; }
    public string SupplierName { get; private set; } = null!;
    public DateTime DebitNoteDate { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = null!;
    public string Status { get; private set; } = "Draft";
    public DateTime CreatedAt { get; private set; }

    private DebitNote() { }

    public static DebitNote Create(Guid tenantId, string debitNoteNumber, Guid? invoiceId,
        string? invoiceNumber, string supplierName, DateTime debitNoteDate, decimal amount, string reason)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, DebitNoteNumber = debitNoteNumber,
            InvoiceId = invoiceId, InvoiceNumber = invoiceNumber, SupplierName = supplierName,
            DebitNoteDate = debitNoteDate, Amount = amount, Reason = reason,
            CreatedAt = DateTime.UtcNow,
        };

    public void Approve()
    {
        if (Status == "Draft") Status = "Approved";
    }
}
