using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Finance.Application;

public class RecurringJournalTemplate : Entity
{
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    // "Monthly" | "Weekly"
    public string Frequency { get; private set; } = null!;
    // 1–28 for Monthly, 1–7 (Mon=1) for Weekly
    public int DayOfPeriod { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime? LastPostedAt { get; private set; }
    public DateTime? NextRunDate { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private readonly List<RecurringJournalLine> _lines = new();
    public IReadOnlyList<RecurringJournalLine> Lines => _lines.AsReadOnly();

    private RecurringJournalTemplate() { }

    public static RecurringJournalTemplate Create(
        Guid tenantId, string name, string? description,
        string frequency, int dayOfPeriod)
    {
        var t = new RecurringJournalTemplate
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name.Trim(),
            Description = description?.Trim(),
            Frequency = frequency,
            DayOfPeriod = dayOfPeriod,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        t.NextRunDate = t.ComputeNextRunDate(DateTime.UtcNow);
        return t;
    }

    public void Update(string name, string? description, string frequency, int dayOfPeriod)
    {
        Name = name.Trim();
        Description = description?.Trim();
        Frequency = frequency;
        DayOfPeriod = dayOfPeriod;
        NextRunDate = ComputeNextRunDate(DateTime.UtcNow);
    }

    public void SetLines(IEnumerable<(Guid AccountId, string AccountCode, string AccountName, string? LineDescription, decimal Debit, decimal Credit)> lines)
    {
        _lines.Clear();
        foreach (var (accountId, accountCode, accountName, desc, debit, credit) in lines)
            _lines.Add(RecurringJournalLine.Create(TenantId, Id, accountId, accountCode, accountName, desc, debit, credit));
    }

    public void ToggleActive() => IsActive = !IsActive;

    public void RecordPosted(DateTime postedAt)
    {
        LastPostedAt = postedAt;
        NextRunDate = ComputeNextRunDate(postedAt);
    }

    private DateTime ComputeNextRunDate(DateTime after)
    {
        if (Frequency == "Weekly")
        {
            // DayOfPeriod: 1=Monday … 7=Sunday (matches DayOfWeek offset)
            var target = (DayOfWeek)((DayOfPeriod % 7)); // 7→0 (Sun), 1→1 (Mon) …
            var next = after.Date.AddDays(1);
            while ((int)next.DayOfWeek != (int)target)
                next = next.AddDays(1);
            return next;
        }
        else // Monthly
        {
            var day = Math.Clamp(DayOfPeriod, 1, 28);
            var candidate = new DateTime(after.Year, after.Month, day);
            if (candidate <= after.Date)
                candidate = candidate.AddMonths(1);
            return candidate;
        }
    }
}

public class RecurringJournalLine : Entity
{
    public Guid TemplateId { get; private set; }
    public Guid AccountId { get; private set; }
    public string AccountCode { get; private set; } = null!;
    public string AccountName { get; private set; } = null!;
    public string? Description { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }

    private RecurringJournalLine() { }

    internal static RecurringJournalLine Create(
        Guid tenantId, Guid templateId, Guid accountId,
        string accountCode, string accountName, string? description,
        decimal debit, decimal credit)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TemplateId = templateId,
            AccountId = accountId,
            AccountCode = accountCode,
            AccountName = accountName,
            Description = description?.Trim(),
            Debit = debit,
            Credit = credit,
        };
}
