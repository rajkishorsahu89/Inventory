using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Finance.Application;

public class BankAccount : Entity
{
    public string AccountName { get; private set; } = null!;
    public string AccountNumber { get; private set; } = null!;
    public string BankName { get; private set; } = null!;
    public decimal OpeningBalance { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BankAccount() { }

    public static BankAccount Create(Guid tenantId, string accountName, string accountNumber,
        string bankName, decimal openingBalance)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, AccountName = accountName,
            AccountNumber = accountNumber, BankName = bankName,
            OpeningBalance = openingBalance, CreatedAt = DateTime.UtcNow,
        };
}

public class BankStatementLine : Entity
{
    public Guid BankAccountId { get; private set; }
    public DateTime TransactionDate { get; private set; }
    public string Description { get; private set; } = null!;
    public decimal Amount { get; private set; }
    public bool IsReconciled { get; private set; }
    public string? Reference { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private BankStatementLine() { }

    public static BankStatementLine Create(Guid tenantId, Guid bankAccountId, DateTime transactionDate,
        string description, decimal amount, string? reference)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BankAccountId = bankAccountId,
            TransactionDate = transactionDate, Description = description, Amount = amount,
            Reference = reference, IsReconciled = false, CreatedAt = DateTime.UtcNow,
        };

    public void Reconcile() => IsReconciled = true;
    public void Unreconcile() => IsReconciled = false;
}
