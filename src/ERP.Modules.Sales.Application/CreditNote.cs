using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class CreditNote : Entity
{
    public string CreditNoteNumber { get; private set; } = null!;
    public Guid InvoiceId { get; private set; }
    public string InvoiceNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public DateTime CreditNoteDate { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = null!;
    public string Status { get; private set; } = "Draft";
    public DateTime CreatedAt { get; private set; }

    private CreditNote() { }

    public static CreditNote Create(Guid tenantId, string creditNoteNumber, Guid invoiceId,
        string invoiceNumber, string customerName, DateTime creditNoteDate, decimal amount, string reason)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, CreditNoteNumber = creditNoteNumber,
            InvoiceId = invoiceId, InvoiceNumber = invoiceNumber, CustomerName = customerName,
            CreditNoteDate = creditNoteDate, Amount = amount, Reason = reason,
            CreatedAt = DateTime.UtcNow,
        };

    public void Approve()
    {
        if (Status == "Draft") Status = "Approved";
    }
}
