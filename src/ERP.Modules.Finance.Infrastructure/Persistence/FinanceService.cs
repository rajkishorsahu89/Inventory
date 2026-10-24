using ERP.Modules.Finance.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence;

public class FinanceService : IFinanceService
{
    private readonly FinanceDbContext _db;

    public FinanceService(FinanceDbContext db) => _db = db;

    // ── Cross-module auto-journal ─────────────────────────────────────────────

    public async Task<bool> TryPostAutoJournalAsync(Guid tenantId, string description, string reference, IReadOnlyList<AutoJournalLine> lines, CancellationToken ct)
    {
        var types = lines.Select(l => l.AccountType).Distinct().ToList();
        var accounts = await _db.Accounts
            .Where(a => a.IsActive && types.Contains(a.Type))
            .ToListAsync(ct);

        var byType = types.ToDictionary(t => t, t => accounts.FirstOrDefault(a => a.Type == t));
        if (byType.Values.Any(a => a is null)) return false;

        var journalLines = lines.Select(l =>
        {
            var acc = byType[l.AccountType]!;
            return new CreateJournalEntryLineRequest(acc.Id, acc.AccountCode, acc.Name, null, l.Debit, l.Credit);
        }).ToList();

        var id = await CreateJournalEntry(tenantId, new CreateJournalEntryRequest(DateTime.UtcNow, description, reference, journalLines), ct);
        await PostJournalEntry(id, ct);
        return true;
    }

    // ── Accounts ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<AccountDto>> GetAccounts(CancellationToken ct)
    {
        var rows = await _db.Accounts.AsNoTracking()
            .OrderBy(a => a.AccountCode)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<Guid> CreateAccount(Guid tenantId, CreateAccountRequest request, CancellationToken ct)
    {
        var account = Account.Create(tenantId, request.AccountCode, request.Name, request.Type, request.Description);
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync(ct);
        return account.Id;
    }

    public async Task UpdateAccount(Guid id, UpdateAccountRequest request, CancellationToken ct)
    {
        var account = await _db.Accounts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Account not found.");
        account.Update(request.AccountCode, request.Name, request.Type, request.Description);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleAccount(Guid id, CancellationToken ct)
    {
        var account = await _db.Accounts.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Account not found.");
        account.ToggleActive();
        await _db.SaveChangesAsync(ct);
    }

    // ── Journal Entries ───────────────────────────────────────────────────────

    public async Task<IReadOnlyList<JournalEntryDto>> GetJournalEntries(CancellationToken ct)
    {
        var rows = await _db.JournalEntries.AsNoTracking().Include(j => j.Lines)
            .OrderByDescending(j => j.EntryDate).ThenByDescending(j => j.CreatedAt)
            .ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<JournalEntryDto?> GetJournalEntry(Guid id, CancellationToken ct)
    {
        var entry = await _db.JournalEntries.AsNoTracking().Include(j => j.Lines)
            .SingleOrDefaultAsync(j => j.Id == id, ct);
        return entry is null ? null : ToDto(entry);
    }

    public async Task<Guid> CreateJournalEntry(Guid tenantId, CreateJournalEntryRequest request, CancellationToken ct)
    {
        var seq = (await _db.JournalEntries.CountAsync(ct)) + 1;
        var entryNumber = $"JE-{seq:D6}";
        var entry = JournalEntry.Create(tenantId, entryNumber, request.EntryDate, request.Description, request.Reference);
        foreach (var l in request.Lines)
            entry.AddLine(tenantId, l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit);
        _db.JournalEntries.Add(entry);
        await _db.SaveChangesAsync(ct);
        return entry.Id;
    }

    public async Task PostJournalEntry(Guid id, CancellationToken ct)
    {
        var entry = await _db.JournalEntries.Include(j => j.Lines)
            .SingleOrDefaultAsync(j => j.Id == id, ct)
            ?? throw new InvalidOperationException("Journal entry not found.");
        entry.Post();

        // Update account balances
        foreach (var line in entry.Lines)
        {
            var account = await _db.Accounts.FindAsync([line.AccountId], ct);
            account?.AdjustBalance(line.Debit, line.Credit);
        }

        await _db.SaveChangesAsync(ct);
    }

    // ── Budgets ───────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<BudgetSummaryDto>> GetBudgets(CancellationToken ct)
    {
        var rows = await _db.Budgets.AsNoTracking().Include(b => b.Lines)
            .OrderByDescending(b => b.Year).ThenBy(b => b.Name)
            .ToListAsync(ct);
        return rows.Select(b => new BudgetSummaryDto(
            b.Id, b.Name, b.Year, b.CreatedAt,
            b.Lines.Count, b.Lines.Sum(l => l.Amount))).ToList();
    }

    public async Task<Guid> CreateBudget(Guid tenantId, CreateBudgetRequest request, CancellationToken ct)
    {
        var budget = Budget.Create(tenantId, request.Name, request.Year);
        _db.Budgets.Add(budget);
        await _db.SaveChangesAsync(ct);
        return budget.Id;
    }

    public async Task<BudgetDetailDto?> GetBudget(Guid id, CancellationToken ct)
    {
        var budget = await _db.Budgets.AsNoTracking().Include(b => b.Lines)
            .SingleOrDefaultAsync(b => b.Id == id, ct);
        if (budget is null) return null;
        return new BudgetDetailDto(budget.Id, budget.Name, budget.Year, budget.CreatedAt,
            budget.Lines.OrderBy(l => l.Month).ThenBy(l => l.AccountCode)
                .Select(l => new BudgetLineDto(l.Id, l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Month, l.Amount))
                .ToList());
    }

    public async Task UpsertBudgetLines(Guid id, Guid tenantId, List<UpsertBudgetLineRequest> lines, CancellationToken ct)
    {
        var budget = await _db.Budgets.Include(b => b.Lines)
            .SingleOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new InvalidOperationException("Budget not found.");
        foreach (var l in lines)
            budget.SetLine(tenantId, l.AccountId, l.AccountCode, l.AccountName, l.AccountType, l.Month, l.Amount);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<BudgetVarianceDto?> GetBudgetVariance(Guid id, CancellationToken ct)
    {
        var budget = await _db.Budgets.AsNoTracking().Include(b => b.Lines)
            .SingleOrDefaultAsync(b => b.Id == id, ct);
        if (budget is null) return null;

        // Load posted journal entry lines for the budget year
        var startDate = new DateTime(budget.Year, 1, 1);
        var endDate = new DateTime(budget.Year, 12, 31);
        var journalLines = await _db.JournalEntryLines.AsNoTracking()
            .Join(_db.JournalEntries.Where(j => j.Status == "Posted" && j.EntryDate >= startDate && j.EntryDate <= endDate),
                l => l.JournalEntryId, j => j.Id, (l, j) => new { l.AccountId, l.AccountCode, l.AccountName, l.Debit, l.Credit, j.EntryDate })
            .ToListAsync(ct);

        // Build actual by accountId + month
        var actuals = journalLines
            .GroupBy(l => new { l.AccountId, Month = l.EntryDate.Month })
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Debit - l.Credit));

        var varianceLines = budget.Lines
            .OrderBy(l => l.Month).ThenBy(l => l.AccountCode)
            .Select(l =>
            {
                var key = new { l.AccountId, Month = l.Month };
                var actual = actuals.TryGetValue(key, out var v) ? v : 0m;
                return new BudgetVarianceLineDto(
                    l.AccountId, l.AccountCode, l.AccountName, l.AccountType,
                    l.Month, l.Amount, actual, l.Amount - actual);
            })
            .ToList();

        return new BudgetVarianceDto(budget.Id, budget.Name, budget.Year, varianceLines);
    }

    // ── Mappers ───────────────────────────────────────────────────────────────

    private static AccountDto ToDto(Account a)
        => new(a.Id, a.AccountCode, a.Name, a.Type, a.Description, a.IsActive, a.Balance, a.CreatedAt);

    private static JournalEntryDto ToDto(JournalEntry j)
        => new(j.Id, j.EntryNumber, j.EntryDate, j.Description, j.Reference, j.Status,
            j.TotalDebit, j.TotalCredit, j.CreatedAt,
            j.Lines.Select(l => new JournalEntryLineDto(l.Id, l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit)).ToList());

    // ── Bank Reconciliation ───────────────────────────────────────────────────

    public async Task<IReadOnlyList<BankAccountDto>> GetBankAccounts(CancellationToken ct)
    {
        var rows = await _db.BankAccounts.AsNoTracking().OrderBy(b => b.AccountName).ToListAsync(ct);
        return rows.Select(b => new BankAccountDto(b.Id, b.AccountName, b.AccountNumber, b.BankName, b.OpeningBalance, b.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateBankAccount(Guid tenantId, CreateBankAccountRequest request, CancellationToken ct)
    {
        var account = BankAccount.Create(tenantId, request.AccountName, request.AccountNumber, request.BankName, request.OpeningBalance);
        _db.BankAccounts.Add(account);
        await _db.SaveChangesAsync(ct);
        return account.Id;
    }

    public async Task<IReadOnlyList<BankStatementLineDto>> GetStatementLines(Guid bankAccountId, CancellationToken ct)
    {
        var rows = await _db.BankStatementLines.AsNoTracking()
            .Where(l => l.BankAccountId == bankAccountId)
            .OrderByDescending(l => l.TransactionDate)
            .ToListAsync(ct);
        return rows.Select(l => new BankStatementLineDto(l.Id, l.BankAccountId, l.TransactionDate, l.Description, l.Amount, l.IsReconciled, l.Reference, l.CreatedAt)).ToList();
    }

    public async Task<Guid> AddStatementLine(Guid tenantId, Guid bankAccountId, AddStatementLineRequest request, CancellationToken ct)
    {
        var line = BankStatementLine.Create(tenantId, bankAccountId, request.TransactionDate, request.Description, request.Amount, request.Reference);
        _db.BankStatementLines.Add(line);
        await _db.SaveChangesAsync(ct);
        return line.Id;
    }

    public async Task ReconcileLine(Guid id, CancellationToken ct)
    {
        var line = await _db.BankStatementLines.SingleOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new InvalidOperationException("Statement line not found.");
        line.Reconcile();
        await _db.SaveChangesAsync(ct);
    }

    public async Task UnreconcileLine(Guid id, CancellationToken ct)
    {
        var line = await _db.BankStatementLines.SingleOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new InvalidOperationException("Statement line not found.");
        line.Unreconcile();
        await _db.SaveChangesAsync(ct);
    }

    // ── Expense Claims ────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ExpenseClaimDto>> GetExpenseClaims(CancellationToken ct)
    {
        var rows = await _db.ExpenseClaims.Include(c => c.Lines).AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return rows.Select(ToExpenseDto).ToList();
    }

    public async Task<Guid> CreateExpenseClaim(Guid tenantId, CreateExpenseClaimRequest request, CancellationToken ct)
    {
        var seq = (await _db.ExpenseClaims.CountAsync(ct)) + 1;
        var claim = ExpenseClaim.Create(tenantId, $"EXP-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}", request.EmployeeName, request.Department, request.Notes);
        foreach (var l in request.Lines)
            claim.AddLine(tenantId, l.Category, l.Description, l.Amount, l.ExpenseDate);
        _db.ExpenseClaims.Add(claim);
        await _db.SaveChangesAsync(ct);
        return claim.Id;
    }

    public async Task SubmitExpenseClaim(Guid id, CancellationToken ct)
    {
        var c = await _db.ExpenseClaims.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new InvalidOperationException("Claim not found.");
        c.Submit();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ApproveExpenseClaim(Guid id, CancellationToken ct)
    {
        var c = await _db.ExpenseClaims.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new InvalidOperationException("Claim not found.");
        c.Approve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task RejectExpenseClaim(Guid id, string reason, CancellationToken ct)
    {
        var c = await _db.ExpenseClaims.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new InvalidOperationException("Claim not found.");
        c.Reject(reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReimburseExpenseClaim(Guid id, CancellationToken ct)
    {
        var c = await _db.ExpenseClaims.SingleOrDefaultAsync(c => c.Id == id, ct) ?? throw new InvalidOperationException("Claim not found.");
        c.Reimburse();
        await _db.SaveChangesAsync(ct);
    }

    private static ExpenseClaimDto ToExpenseDto(ExpenseClaim c)
        => new(c.Id, c.ClaimNumber, c.EmployeeName, c.Department, c.SubmittedAt, c.TotalAmount, c.Status, c.Notes, c.RejectionReason, c.CreatedAt,
            c.Lines.Select(l => new ExpenseClaimLineDto(l.Id, l.Category, l.Description, l.Amount, l.ExpenseDate)).ToList());

    // ── GST Returns ───────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<GstReturnDto>> GetGstReturns(CancellationToken ct)
    {
        var rows = await _db.GstReturns.AsNoTracking()
            .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month)
            .ToListAsync(ct);
        return rows.Select(r => new GstReturnDto(r.Id, r.ReturnNumber, r.Year, r.Month, r.OutputTax, r.InputTax, r.NetTax, r.Status, r.FiledAt, r.CreatedAt)).ToList();
    }

    public async Task<Guid> DraftGstReturn(Guid tenantId, DraftGstReturnRequest request, CancellationToken ct)
    {
        var seq = (await _db.GstReturns.CountAsync(ct)) + 1;
        var number = $"GSTR-{request.Year:D4}{request.Month:D2}-{seq:D3}";
        var ret = GstReturn.Create(tenantId, number, request.Year, request.Month, request.OutputTax, request.InputTax, request.NetTax);
        _db.GstReturns.Add(ret);
        await _db.SaveChangesAsync(ct);
        return ret.Id;
    }

    public async Task FileGstReturn(Guid id, CancellationToken ct)
    {
        var ret = await _db.GstReturns.SingleOrDefaultAsync(r => r.Id == id, ct) ?? throw new InvalidOperationException("GST return not found.");
        ret.File();
        await _db.SaveChangesAsync(ct);
    }

    // ── Recurring Journal Templates ───────────────────────────────────────────

    public async Task<IReadOnlyList<RecurringTemplateSummaryDto>> GetRecurringTemplates(CancellationToken ct)
    {
        var rows = await _db.RecurringJournalTemplates.AsNoTracking()
            .Include(t => t.Lines)
            .OrderBy(t => t.Name)
            .ToListAsync(ct);
        return rows.Select(ToTemplateSummary).ToList();
    }

    public async Task<RecurringTemplateDetailDto?> GetRecurringTemplate(Guid id, CancellationToken ct)
    {
        var t = await _db.RecurringJournalTemplates.AsNoTracking()
            .Include(t => t.Lines)
            .SingleOrDefaultAsync(t => t.Id == id, ct);
        return t is null ? null : ToTemplateDetail(t);
    }

    public async Task<Guid> CreateRecurringTemplate(Guid tenantId, CreateRecurringTemplateRequest request, CancellationToken ct)
    {
        var t = RecurringJournalTemplate.Create(tenantId, request.Name, request.Description, request.Frequency, request.DayOfPeriod);
        t.SetLines(request.Lines.Select(l => (l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit)));
        _db.RecurringJournalTemplates.Add(t);
        await _db.SaveChangesAsync(ct);
        return t.Id;
    }

    public async Task UpdateRecurringTemplate(Guid id, UpdateRecurringTemplateRequest request, CancellationToken ct)
    {
        var t = await _db.RecurringJournalTemplates.Include(t => t.Lines)
            .SingleOrDefaultAsync(t => t.Id == id, ct) ?? throw new InvalidOperationException("Template not found.");
        t.Update(request.Name, request.Description, request.Frequency, request.DayOfPeriod);
        t.SetLines(request.Lines.Select(l => (l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit)));
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteRecurringTemplate(Guid id, CancellationToken ct)
    {
        var t = await _db.RecurringJournalTemplates.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Template not found.");
        _db.RecurringJournalTemplates.Remove(t);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleRecurringTemplate(Guid id, CancellationToken ct)
    {
        var t = await _db.RecurringJournalTemplates.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Template not found.");
        t.ToggleActive();
        await _db.SaveChangesAsync(ct);
    }

    private static RecurringTemplateSummaryDto ToTemplateSummary(RecurringJournalTemplate t)
        => new(t.Id, t.Name, t.Description, t.Frequency, t.DayOfPeriod, t.IsActive, t.LastPostedAt, t.NextRunDate, t.Lines.Count, t.CreatedAt);

    private static RecurringTemplateDetailDto ToTemplateDetail(RecurringJournalTemplate t)
        => new(t.Id, t.Name, t.Description, t.Frequency, t.DayOfPeriod, t.IsActive, t.LastPostedAt, t.NextRunDate, t.CreatedAt,
            t.Lines.Select(l => new RecurringTemplateLineDto(l.Id, l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit)).ToList());
}
