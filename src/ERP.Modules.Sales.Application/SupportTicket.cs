using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Sales.Application;

public class SupportTicket : Entity
{
    public string TicketNumber { get; private set; } = null!;
    public string CustomerName { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string Status { get; private set; } = "Open";
    public string Priority { get; private set; } = "Medium";
    public string? AssignedTo { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }

    private SupportTicket() { }

    public static SupportTicket Create(Guid tenantId, string ticketNumber, string customerName,
        string subject, string description, string priority)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, TicketNumber = ticketNumber,
            CustomerName = customerName, Subject = subject, Description = description,
            Priority = priority, CreatedAt = DateTime.UtcNow,
        };

    public void Assign(string assignedTo) { AssignedTo = assignedTo; Status = "InProgress"; }
    public void Resolve() { if (Status is "Open" or "InProgress") { Status = "Resolved"; ResolvedAt = DateTime.UtcNow; } }
    public void Close() { if (Status == "Resolved") Status = "Closed"; }
    public void Reopen() { if (Status is "Resolved" or "Closed") { Status = "Open"; ResolvedAt = null; } }
}

public class TicketComment : Entity
{
    public Guid TicketId { get; private set; }
    public string Author { get; private set; } = null!;
    public string Content { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private TicketComment() { }

    public static TicketComment Create(Guid tenantId, Guid ticketId, string author, string content)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, TicketId = ticketId,
            Author = author, Content = content, CreatedAt = DateTime.UtcNow,
        };
}
