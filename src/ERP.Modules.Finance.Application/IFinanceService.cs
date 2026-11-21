namespace ERP.Modules.Finance.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record AccountDto(Guid Id, string AccountCode, string Name, string Type, string? Description, bool IsActive, decimal Balance, DateTime CreatedAt);

public record JournalEntryLineDto(Guid Id, Guid AccountId, string AccountCode, string AccountName, string? Description, decimal Debit, decimal Credit);

public record JournalEntryDto(Guid Id, string EntryNumber, DateTime EntryDate, string Description, string? Reference, string Status, decimal TotalDebit, decimal TotalCredit, DateTime CreatedAt, IReadOnlyList<JournalEntryLineDto> Lines, string ApprovalStatus = "None", string? ApprovalRejectionReason = null);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateAccountRequest(string AccountCode, string Name, string Type, string? Description);
public record UpdateAccountRequest(string AccountCode, string Name, string Type, string? Description);

public record CreateJournalEntryLineRequest(Guid AccountId, string AccountCode, string AccountName, string? Description, decimal Debit, decimal Credit);
public record CreateJournalEntryRequest(DateTime EntryDate, string Description, string? Reference, List<CreateJournalEntryLineRequest> Lines);

public record CreateBudgetRequest(string Name, int Year);
public record UpsertBudgetLineRequest(Guid AccountId, string AccountCode, string AccountName, string AccountType, int Month, decimal Amount);

// ── Budget DTOs ───────────────────────────────────────────────────────────────

public record BudgetSummaryDto(Guid Id, string Name, int Year, DateTime CreatedAt, int LineCount, decimal TotalBudget);
public record BudgetLineDto(Guid Id, Guid AccountId, string AccountCode, string AccountName, string AccountType, int Month, decimal Amount);
public record BudgetDetailDto(Guid Id, string Name, int Year, DateTime CreatedAt, IReadOnlyList<BudgetLineDto> Lines);

public record BudgetVarianceLineDto(
    Guid AccountId, string AccountCode, string AccountName, string AccountType,
    int Month, decimal Budgeted, decimal Actual, decimal Variance);
public record BudgetVarianceDto(Guid BudgetId, string BudgetName, int Year, IReadOnlyList<BudgetVarianceLineDto> Lines);

// ── Recurring Journal Templates ───────────────────────────────────────────────

public record RecurringTemplateLineDto(Guid Id, Guid AccountId, string AccountCode, string AccountName, string? Description, decimal Debit, decimal Credit);
public record RecurringTemplateSummaryDto(Guid Id, string Name, string? Description, string Frequency, int DayOfPeriod, bool IsActive, DateTime? LastPostedAt, DateTime? NextRunDate, int LineCount, DateTime CreatedAt);
public record RecurringTemplateDetailDto(Guid Id, string Name, string? Description, string Frequency, int DayOfPeriod, bool IsActive, DateTime? LastPostedAt, DateTime? NextRunDate, DateTime CreatedAt, IReadOnlyList<RecurringTemplateLineDto> Lines);

public record CreateRecurringTemplateRequest(string Name, string? Description, string Frequency, int DayOfPeriod, List<RecurringTemplateLineRequest> Lines);
public record UpdateRecurringTemplateRequest(string Name, string? Description, string Frequency, int DayOfPeriod, List<RecurringTemplateLineRequest> Lines);
public record RecurringTemplateLineRequest(Guid AccountId, string AccountCode, string AccountName, string? Description, decimal Debit, decimal Credit);

// ── Cross-module auto-journal ─────────────────────────────────────────────────

// Lets Sales/Purchasing post a balanced journal entry without knowing specific
// account IDs — looks up the first active account of each requested type.
// Returns false (does not throw) when the org has no account of a required type.
public record AutoJournalLine(string AccountType, decimal Debit, decimal Credit);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IFinanceService
{
    Task<bool> TryPostAutoJournalAsync(Guid tenantId, string description, string reference, IReadOnlyList<AutoJournalLine> lines, CancellationToken ct);

    Task<IReadOnlyList<AccountDto>> GetAccounts(CancellationToken ct);
    Task<Guid> CreateAccount(Guid tenantId, CreateAccountRequest request, CancellationToken ct);
    Task UpdateAccount(Guid id, UpdateAccountRequest request, CancellationToken ct);
    Task ToggleAccount(Guid id, CancellationToken ct);

    Task<IReadOnlyList<JournalEntryDto>> GetJournalEntries(CancellationToken ct);
    Task<JournalEntryDto?> GetJournalEntry(Guid id, CancellationToken ct);
    Task<Guid> CreateJournalEntry(Guid tenantId, CreateJournalEntryRequest request, CancellationToken ct);
    Task PostJournalEntry(Guid id, CancellationToken ct);

    Task<IReadOnlyList<BudgetSummaryDto>> GetBudgets(CancellationToken ct);
    Task<Guid> CreateBudget(Guid tenantId, CreateBudgetRequest request, CancellationToken ct);
    Task<BudgetDetailDto?> GetBudget(Guid id, CancellationToken ct);
    Task UpsertBudgetLines(Guid id, Guid tenantId, List<UpsertBudgetLineRequest> lines, CancellationToken ct);
    Task<BudgetVarianceDto?> GetBudgetVariance(Guid id, CancellationToken ct);

    // Bank Reconciliation
    Task<IReadOnlyList<BankAccountDto>> GetBankAccounts(CancellationToken ct);
    Task<Guid> CreateBankAccount(Guid tenantId, CreateBankAccountRequest request, CancellationToken ct);
    Task<IReadOnlyList<BankStatementLineDto>> GetStatementLines(Guid bankAccountId, CancellationToken ct);
    Task<Guid> AddStatementLine(Guid tenantId, Guid bankAccountId, AddStatementLineRequest request, CancellationToken ct);
    Task ReconcileLine(Guid id, CancellationToken ct);
    Task UnreconcileLine(Guid id, CancellationToken ct);

    // GST Returns
    Task<IReadOnlyList<GstReturnDto>> GetGstReturns(CancellationToken ct);
    Task<Guid> DraftGstReturn(Guid tenantId, DraftGstReturnRequest request, CancellationToken ct);
    Task FileGstReturn(Guid id, CancellationToken ct);

    // Recurring Journal Templates
    Task<IReadOnlyList<RecurringTemplateSummaryDto>> GetRecurringTemplates(CancellationToken ct);
    Task<RecurringTemplateDetailDto?> GetRecurringTemplate(Guid id, CancellationToken ct);
    Task<Guid> CreateRecurringTemplate(Guid tenantId, CreateRecurringTemplateRequest request, CancellationToken ct);
    Task UpdateRecurringTemplate(Guid id, UpdateRecurringTemplateRequest request, CancellationToken ct);
    Task DeleteRecurringTemplate(Guid id, CancellationToken ct);
    Task ToggleRecurringTemplate(Guid id, CancellationToken ct);

    // Expense Claims
    Task<IReadOnlyList<ExpenseClaimDto>> GetExpenseClaims(CancellationToken ct);
    Task<Guid> CreateExpenseClaim(Guid tenantId, CreateExpenseClaimRequest request, CancellationToken ct);
    Task SubmitExpenseClaim(Guid id, CancellationToken ct);
    Task ApproveExpenseClaim(Guid id, CancellationToken ct);
    Task RejectExpenseClaim(Guid id, string reason, CancellationToken ct);
    Task ReimburseExpenseClaim(Guid id, CancellationToken ct);
    Task AttachExpenseReceipt(Guid id, Stream content, string fileName, string contentType, CancellationToken ct);
    Task<(Stream Content, string FileName, string ContentType)> GetExpenseAttachment(Guid id, CancellationToken ct);

    // Financial Periods
    Task<IReadOnlyList<FinancialPeriodDto>> GetFinancialPeriods(CancellationToken ct);
    Task GeneratePeriods(Guid tenantId, int year, CancellationToken ct);
    Task CloseFinancialPeriod(Guid tenantId, int year, int month, string closedBy, CancellationToken ct);
    Task ReopenFinancialPeriod(Guid tenantId, int year, int month, CancellationToken ct);

    // Journal Approval
    Task ApproveJournalEntry(Guid id, CancellationToken ct);
    Task RejectJournalEntry(Guid id, string reason, CancellationToken ct);

    // Bank Auto-Matching
    Task<int> AutoMatchStatementLines(Guid bankAccountId, CancellationToken ct);

    // FX Revaluation
    Task<Guid> CreateRevaluationJournal(Guid tenantId, string fromCurrency, decimal newRate, string description, CancellationToken ct);

    // Asset Depreciation (called from Assets module)
    Task<Guid> PostAssetDepreciationJournal(Guid tenantId, Guid assetId, string assetName, decimal amount, DateTime periodDate, CancellationToken ct);
}

// Financial Periods
public record FinancialPeriodDto(Guid Id, int Year, int Month, bool IsClosed, DateTime? ClosedAt, string? ClosedBy);

public record BankAccountDto(Guid Id, string AccountName, string AccountNumber, string BankName, decimal OpeningBalance, DateTime CreatedAt);
public record CreateBankAccountRequest(string AccountName, string AccountNumber, string BankName, decimal OpeningBalance);
public record BankStatementLineDto(Guid Id, Guid BankAccountId, DateTime TransactionDate, string Description, decimal Amount, bool IsReconciled, string? Reference, DateTime CreatedAt);
public record AddStatementLineRequest(DateTime TransactionDate, string Description, decimal Amount, string? Reference);

// GST Returns
public record GstReturnDto(Guid Id, string ReturnNumber, int Year, int Month, decimal OutputTax, decimal InputTax, decimal NetTax, string Status, DateTime? FiledAt, DateTime CreatedAt);
public record DraftGstReturnRequest(int Year, int Month, decimal OutputTax, decimal InputTax, decimal NetTax);

// Expense Claims
public record ExpenseClaimDto(Guid Id, string ClaimNumber, string EmployeeName, string Department, DateTime SubmittedAt, decimal TotalAmount, string Status, string? Notes, string? RejectionReason, DateTime CreatedAt, IReadOnlyList<ExpenseClaimLineDto> Lines, string? AttachmentFileName = null);
public record ExpenseClaimLineDto(Guid Id, string Category, string Description, decimal Amount, DateTime ExpenseDate);
public record CreateExpenseClaimRequest(string EmployeeName, string Department, string? Notes, List<CreateExpenseLineRequest> Lines);
public record CreateExpenseLineRequest(string Category, string Description, decimal Amount, DateTime ExpenseDate);
