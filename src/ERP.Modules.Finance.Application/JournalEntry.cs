using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Finance.Application;

public class JournalEntry : Entity
{
    public string EntryNumber { get; private set; } = null!;
    public DateTime EntryDate { get; private set; }
    public string Description { get; private set; } = null!;
    public string? Reference { get; private set; }
    public string Status { get; private set; } = "Draft"; // Draft / Posted / PendingApproval
    public string ApprovalStatus { get; private set; } = "None"; // None / PendingApproval / Approved / Rejected
    public string? ApprovalRejectionReason { get; private set; }
    public decimal TotalDebit { get; private set; }
    public decimal TotalCredit { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<JournalEntryLine> _lines = new();
    public IReadOnlyList<JournalEntryLine> Lines => _lines.AsReadOnly();

    private JournalEntry() { }

    public static JournalEntry Create(Guid tenantId, string entryNumber, DateTime entryDate, string description, string? reference)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EntryNumber = entryNumber,
            EntryDate = entryDate,
            Description = description.Trim(),
            Reference = reference?.Trim(),
            Status = "Draft",
            TotalDebit = 0m,
            TotalCredit = 0m,
            CreatedAt = DateTime.UtcNow,
        };

    public void AddLine(Guid tenantId, Guid accountId, string accountCode, string accountName, string? description, decimal debit, decimal credit)
    {
        var line = JournalEntryLine.Create(tenantId, Id, accountId, accountCode, accountName, description, debit, credit);
        _lines.Add(line);
        TotalDebit += debit;
        TotalCredit += credit;
    }

    public void Post()
    {
        if (Status == "Posted") throw new InvalidOperationException("Journal entry is already posted.");
        Status = "Posted";
    }

    public void SubmitForApproval()
    {
        if (Status != "Draft") throw new InvalidOperationException("Only draft entries can be submitted for approval.");
        ApprovalStatus = "PendingApproval";
        Status = "PendingApproval";
    }

    public void ApproveEntry()
    {
        if (ApprovalStatus != "PendingApproval") throw new InvalidOperationException("Entry is not pending approval.");
        ApprovalStatus = "Approved";
        Status = "Draft";
    }

    public void RejectEntry(string reason)
    {
        if (ApprovalStatus != "PendingApproval") throw new InvalidOperationException("Entry is not pending approval.");
        ApprovalStatus = "Rejected";
        ApprovalRejectionReason = reason;
        Status = "Draft";
    }
}

public class JournalEntryLine : Entity
{
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public string AccountCode { get; private set; } = null!;
    public string AccountName { get; private set; } = null!;
    public string? Description { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }

    private JournalEntryLine() { }

    public static JournalEntryLine Create(Guid tenantId, Guid journalEntryId, Guid accountId, string accountCode, string accountName, string? description, decimal debit, decimal credit)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            JournalEntryId = journalEntryId,
            AccountId = accountId,
            AccountCode = accountCode,
            AccountName = accountName,
            Description = description?.Trim(),
            Debit = debit,
            Credit = credit,
        };
}
