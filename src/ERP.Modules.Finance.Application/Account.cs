using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Finance.Application;

public class Account : Entity
{
    public string AccountCode { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string Type { get; private set; } = null!; // Asset / Liability / Equity / Revenue / Expense
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public decimal Balance { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Account() { }

    public static Account Create(Guid tenantId, string accountCode, string name, string type, string? description)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AccountCode = accountCode.Trim(),
            Name = name.Trim(),
            Type = type,
            Description = description?.Trim(),
            IsActive = true,
            Balance = 0m,
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(string accountCode, string name, string type, string? description)
    {
        AccountCode = accountCode.Trim();
        Name = name.Trim();
        Type = type;
        Description = description?.Trim();
    }

    public void ToggleActive() => IsActive = !IsActive;

    public void AdjustBalance(decimal debit, decimal credit)
    {
        // For asset/expense accounts: debit increases, credit decreases
        // For liability/equity/revenue: credit increases, debit decreases
        if (Type is "Asset" or "Expense")
            Balance += debit - credit;
        else
            Balance += credit - debit;
    }
}
