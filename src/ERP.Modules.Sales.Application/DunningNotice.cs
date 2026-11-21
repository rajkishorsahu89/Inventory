using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class DunningNotice : Entity
{
    public string NoticeNumber { get; private set; } = null!;
    public Guid InvoiceId { get; private set; }
    public string InvoiceNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public decimal OutstandingAmount { get; private set; }
    public DateTime DueDate { get; private set; }
    public int DaysOverdue { get; private set; }
    public int Level { get; private set; } // 1=First Reminder, 2=Second Reminder, 3=Final Notice
    public DateTime SentDate { get; private set; }
    public string Status { get; private set; } = "Sent"; // Sent | Acknowledged | Paid
    public string? Notes { get; private set; }

    private DunningNotice() { }

    public static DunningNotice Create(Guid tenantId, string noticeNumber, Guid invoiceId, string invoiceNumber,
        string customerName, decimal outstandingAmount, DateTime dueDate, int daysOverdue, int level, string? notes = null)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, NoticeNumber = noticeNumber,
            InvoiceId = invoiceId, InvoiceNumber = invoiceNumber, CustomerName = customerName,
            OutstandingAmount = outstandingAmount, DueDate = dueDate, DaysOverdue = daysOverdue,
            Level = level, SentDate = DateTime.UtcNow, Notes = notes,
        };

    public void Acknowledge() { if (Status == "Sent") Status = "Acknowledged"; }
    public void MarkPaid() { Status = "Paid"; }
}
