namespace ERP.Modules.Finance.Application;

public class Budget
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public List<BudgetLine> Lines { get; private set; } = new();

    private Budget() { }

    public static Budget Create(Guid tenantId, string name, int year)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, Name = name, Year = year, CreatedAt = DateTime.UtcNow };

    public void UpdateName(string name) => Name = name;

    public void SetLine(Guid tenantId, Guid accountId, string accountCode, string accountName, string accountType, int month, decimal amount)
    {
        var existing = Lines.FirstOrDefault(l => l.AccountId == accountId && l.Month == month);
        if (existing is not null)
            existing.UpdateAmount(amount);
        else
            Lines.Add(BudgetLine.Create(tenantId, Id, accountId, accountCode, accountName, accountType, month, amount));
    }
}

public class BudgetLine
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid BudgetId { get; private set; }
    public Guid AccountId { get; private set; }
    public string AccountCode { get; private set; } = string.Empty;
    public string AccountName { get; private set; } = string.Empty;
    public string AccountType { get; private set; } = string.Empty;
    public int Month { get; private set; }
    public decimal Amount { get; private set; }

    private BudgetLine() { }

    public static BudgetLine Create(Guid tenantId, Guid budgetId, Guid accountId, string accountCode, string accountName, string accountType, int month, decimal amount)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, BudgetId = budgetId, AccountId = accountId, AccountCode = accountCode, AccountName = accountName, AccountType = accountType, Month = month, Amount = amount };

    public void UpdateAmount(decimal amount) => Amount = amount;
}
