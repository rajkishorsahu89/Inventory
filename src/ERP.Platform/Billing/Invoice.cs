namespace ERP.Platform.Billing;

public class Invoice
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string InvoiceNumber { get; private set; } = null!;
    public string Status { get; private set; } = null!; // Draft | Open | Paid | Void
    public decimal AmountDue { get; private set; }
    public decimal AmountPaid { get; private set; }
    public DateTime PeriodStart { get; private set; }
    public DateTime PeriodEnd { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string? RazorpayOrderId { get; private set; }
    public string? RazorpayPaymentId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<InvoiceLine> _lines = [];
    public IReadOnlyList<InvoiceLine> Lines => _lines.AsReadOnly();

    private Invoice() { }

    public static Invoice Create(Guid organisationId, string invoiceNumber, decimal amount,
        DateTime periodStart, DateTime periodEnd, string? razorpayOrderId = null)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            InvoiceNumber = invoiceNumber,
            Status = "Open",
            AmountDue = amount,
            AmountPaid = 0,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            RazorpayOrderId = razorpayOrderId,
            CreatedAt = DateTime.UtcNow,
        };

    public void AddLine(string description, int quantity, decimal unitPrice)
        => _lines.Add(InvoiceLine.Create(Id, description, quantity, unitPrice));

    public void MarkPaid(string razorpayPaymentId)
    {
        Status = "Paid";
        AmountPaid = AmountDue;
        RazorpayPaymentId = razorpayPaymentId;
        PaidAt = DateTime.UtcNow;
    }

    public void Void() => Status = "Void";

    public void SetRazorpayOrder(string orderId) => RazorpayOrderId = orderId;
}

public class InvoiceLine
{
    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public string Description { get; private set; } = null!;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Amount { get; private set; }

    private InvoiceLine() { }

    internal static InvoiceLine Create(Guid invoiceId, string description, int quantity, decimal unitPrice)
        => new()
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoiceId,
            Description = description,
            Quantity = quantity,
            UnitPrice = unitPrice,
            Amount = quantity * unitPrice,
        };
}
