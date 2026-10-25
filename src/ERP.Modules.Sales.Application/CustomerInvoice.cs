using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class CustomerInvoice : Entity
{
    public Guid SoId { get; private set; }
    public string SoNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public string? CustomerEmail { get; private set; }
    public string InvoiceNumber { get; private set; } = null!;
    public DateTime InvoiceDate { get; private set; }
    public DateTime? DueDate { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal AmountPaid { get; private set; }
    public string Status { get; private set; } = "Unpaid";
    public string? Notes { get; private set; }
    public DateTime? LastOverdueReminderSentAt { get; private set; }

    private CustomerInvoice() { }

    public static CustomerInvoice Create(Guid tenantId, Guid soId, string soNumber, string customerName,
        string? customerEmail, string invoiceNumber, DateTime invoiceDate, DateTime? dueDate,
        decimal totalAmount, string? notes)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, SoId = soId, SoNumber = soNumber,
            CustomerName = customerName.Trim(), CustomerEmail = customerEmail?.Trim(),
            InvoiceNumber = invoiceNumber.Trim(), InvoiceDate = invoiceDate,
            DueDate = dueDate, TotalAmount = totalAmount, AmountPaid = 0, Status = "Unpaid", Notes = notes?.Trim(),
        };

    public void RecordPayment(decimal amount)
    {
        AmountPaid = Math.Min(AmountPaid + amount, TotalAmount);
        Status = AmountPaid >= TotalAmount ? "Paid" : "PartiallyPaid";
    }

    public void RecordOverdueReminderSent(DateTime sentAt)
        => LastOverdueReminderSentAt = sentAt;
}
