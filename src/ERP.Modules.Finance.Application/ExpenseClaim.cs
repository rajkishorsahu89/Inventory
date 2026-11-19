using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Finance.Application;

public class ExpenseClaim : Entity
{
    public string ClaimNumber { get; private set; } = null!;
    public string EmployeeName { get; private set; } = null!;
    public string Department { get; private set; } = null!;
    public DateTime SubmittedAt { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string Status { get; private set; } = "Draft";
    public string? Notes { get; private set; }
    public string? RejectionReason { get; private set; }
    public string? AttachmentFileName { get; private set; }
    public string? AttachmentStorageKey { get; private set; }
    public string? AttachmentContentType { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<ExpenseClaimLine> _lines = new();
    public IReadOnlyList<ExpenseClaimLine> Lines => _lines.AsReadOnly();

    private ExpenseClaim() { }

    public static ExpenseClaim Create(Guid tenantId, string claimNumber, string employeeName, string department, string? notes)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, ClaimNumber = claimNumber, EmployeeName = employeeName, Department = department, Notes = notes, SubmittedAt = DateTime.UtcNow, CreatedAt = DateTime.UtcNow };

    public void AddLine(Guid tenantId, string category, string description, decimal amount, DateTime date)
    {
        _lines.Add(ExpenseClaimLine.Create(tenantId, Id, category, description, amount, date));
        TotalAmount = _lines.Sum(l => l.Amount);
    }

    public void Submit() { if (Status == "Draft") Status = "Submitted"; }
    public void Approve() { if (Status == "Submitted") Status = "Approved"; }
    public void Reject(string reason) { if (Status == "Submitted") { Status = "Rejected"; RejectionReason = reason; } }
    public void Reimburse() { if (Status == "Approved") Status = "Reimbursed"; }

    public void SetAttachment(string fileName, string storageKey, string contentType)
    {
        AttachmentFileName = fileName;
        AttachmentStorageKey = storageKey;
        AttachmentContentType = contentType;
    }
}

public class ExpenseClaimLine : Entity
{
    public Guid ExpenseClaimId { get; set; }
    public string Category { get; set; } = null!;
    public string Description { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; }

    internal static ExpenseClaimLine Create(Guid tenantId, Guid claimId, string category, string description, decimal amount, DateTime date)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, ExpenseClaimId = claimId, Category = category, Description = description, Amount = amount, ExpenseDate = date };
}
