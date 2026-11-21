using ERP.Modules.Finance.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence;

public class FinanceService : IFinanceService
{
    private readonly FinanceDbContext _db;
    private readonly IExpenseAttachmentStorage _expenseStorage;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".pdf", "application/pdf" }, { ".jpg", "image/jpeg" }, { ".jpeg", "image/jpeg" },
        { ".png", "image/png" }, { ".webp", "image/webp" },
    };

    public FinanceService(FinanceDbContext db, IExpenseAttachmentStorage expenseStorage)
    {
        _db = db;
        _expenseStorage = expenseStorage;
    }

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

    private const decimal ApprovalThreshold = 100_000m;

    public async Task PostJournalEntry(Guid id, CancellationToken ct)
    {
        var entry = await _db.JournalEntries.Include(j => j.Lines)
            .SingleOrDefaultAsync(j => j.Id == id, ct)
            ?? throw new InvalidOperationException("Journal entry not found.");

        var period = await _db.FinancialPeriods.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Year == entry.EntryDate.Year && p.Month == entry.EntryDate.Month, ct);
        if (period is { IsClosed: true })
            throw new InvalidOperationException(
                $"Financial period {entry.EntryDate:MMM yyyy} is closed. Reopen it before posting journal entries.");

        if (entry.TotalDebit > ApprovalThreshold && entry.ApprovalStatus == "None")
        {
            entry.SubmitForApproval();
            await _db.SaveChangesAsync(ct);
            return;
        }

        entry.Post();
        foreach (var line in entry.Lines)
        {
            var account = await _db.Accounts.FindAsync([line.AccountId], ct);
            account?.AdjustBalance(line.Debit, line.Credit);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task ApproveJournalEntry(Guid id, CancellationToken ct)
    {
        var entry = await _db.JournalEntries.Include(j => j.Lines)
            .SingleOrDefaultAsync(j => j.Id == id, ct)
            ?? throw new InvalidOperationException("Journal entry not found.");
        entry.ApproveEntry();
        entry.Post();
        foreach (var line in entry.Lines)
        {
            var account = await _db.Accounts.FindAsync([line.AccountId], ct);
            account?.AdjustBalance(line.Debit, line.Credit);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task RejectJournalEntry(Guid id, string reason, CancellationToken ct)
    {
        var entry = await _db.JournalEntries.SingleOrDefaultAsync(j => j.Id == id, ct)
            ?? throw new InvalidOperationException("Journal entry not found.");
        entry.RejectEntry(reason);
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
            j.Lines.Select(l => new JournalEntryLineDto(l.Id, l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit)).ToList(),
            j.ApprovalStatus, j.ApprovalRejectionReason);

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
            c.Lines.Select(l => new ExpenseClaimLineDto(l.Id, l.Category, l.Description, l.Amount, l.ExpenseDate)).ToList(),
            c.AttachmentFileName);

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

    // ── Expense Receipt Attachment ─────────────────────────────────────────────

    public async Task AttachExpenseReceipt(Guid id, Stream content, string fileName, string contentType, CancellationToken ct)
    {
        var ext = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(ext))
            throw new InvalidOperationException($"File type '{ext}' is not allowed.");
        var claim = await _db.ExpenseClaims.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Expense claim not found.");
        var storageKey = await _expenseStorage.Save(claim.TenantId, id, ext, content, ct);
        claim.SetAttachment(Path.GetFileName(fileName), storageKey, MimeTypes.GetValueOrDefault(ext, "application/octet-stream"));
        await _db.SaveChangesAsync(ct);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> GetExpenseAttachment(Guid id, CancellationToken ct)
    {
        var claim = await _db.ExpenseClaims.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new InvalidOperationException("Expense claim not found.");
        if (claim.AttachmentStorageKey is null) throw new InvalidOperationException("No attachment on this claim.");
        var stream = await _expenseStorage.Open(claim.AttachmentStorageKey, ct);
        return (stream, claim.AttachmentFileName ?? "receipt", claim.AttachmentContentType ?? "application/octet-stream");
    }

    // ── Financial Periods ──────────────────────────────────────────────────────

    public async Task<IReadOnlyList<FinancialPeriodDto>> GetFinancialPeriods(CancellationToken ct)
    {
        var rows = await _db.FinancialPeriods.AsNoTracking()
            .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month)
            .ToListAsync(ct);
        return rows.Select(p => new FinancialPeriodDto(p.Id, p.Year, p.Month, p.IsClosed, p.ClosedAt, p.ClosedBy)).ToList();
    }

    public async Task GeneratePeriods(Guid tenantId, int year, CancellationToken ct)
    {
        var existing = await _db.FinancialPeriods
            .Where(p => p.Year == year)
            .Select(p => p.Month)
            .ToListAsync(ct);
        var existingSet = new HashSet<int>(existing);
        for (int m = 1; m <= 12; m++)
        {
            if (!existingSet.Contains(m))
                _db.FinancialPeriods.Add(FinancialPeriod.Create(tenantId, year, m));
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task CloseFinancialPeriod(Guid tenantId, int year, int month, string closedBy, CancellationToken ct)
    {
        var period = await _db.FinancialPeriods.SingleOrDefaultAsync(p => p.Year == year && p.Month == month, ct);
        if (period is null)
        {
            period = FinancialPeriod.Create(tenantId, year, month);
            _db.FinancialPeriods.Add(period);
        }
        period.Close(closedBy);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReopenFinancialPeriod(Guid tenantId, int year, int month, CancellationToken ct)
    {
        var period = await _db.FinancialPeriods.SingleOrDefaultAsync(p => p.Year == year && p.Month == month, ct);
        if (period is null) return;
        period.Reopen();
        await _db.SaveChangesAsync(ct);
    }

    // ── Bank Auto-Matching ─────────────────────────────────────────────────────

    public async Task<int> AutoMatchStatementLines(Guid bankAccountId, CancellationToken ct)
    {
        var unmatched = await _db.BankStatementLines
            .Where(l => l.BankAccountId == bankAccountId && !l.IsReconciled)
            .ToListAsync(ct);

        var postedJournalLines = await _db.JournalEntryLines.AsNoTracking()
            .Join(_db.JournalEntries.Where(j => j.Status == "Posted"),
                l => l.JournalEntryId, j => j.Id,
                (l, j) => new { l.Id, l.Debit, l.Credit, j.EntryDate })
            .ToListAsync(ct);

        int matched = 0;
        foreach (var stmtLine in unmatched)
        {
            var candidate = postedJournalLines.FirstOrDefault(jl =>
                Math.Abs(Math.Abs(jl.Debit - jl.Credit) - Math.Abs(stmtLine.Amount)) <= 1m &&
                Math.Abs((jl.EntryDate - stmtLine.TransactionDate).TotalDays) <= 3);
            if (candidate is null) continue;
            stmtLine.Reconcile();
            matched++;
        }

        if (matched > 0) await _db.SaveChangesAsync(ct);
        return matched;
    }

    // ── FX Revaluation Journal ─────────────────────────────────────────────────

    public async Task<Guid> CreateRevaluationJournal(Guid tenantId, string fromCurrency, decimal newRate, string description, CancellationToken ct)
    {
        var accounts = await _db.Accounts.Where(a => a.IsActive).ToListAsync(ct);
        var fxGains = accounts.FirstOrDefault(a => a.Type == "Revenue" || a.Name.Contains("FX") || a.Name.Contains("Exchange"));
        var cashAccount = accounts.FirstOrDefault(a => a.Type == "Asset");
        if (fxGains is null || cashAccount is null)
            throw new InvalidOperationException("Required accounts (Asset, Revenue) not found in chart of accounts.");

        var seq = (await _db.JournalEntries.CountAsync(ct)) + 1;
        var entryNumber = $"JE-{seq:D6}";
        var entry = JournalEntry.Create(tenantId, entryNumber, DateTime.UtcNow,
            description.Length > 0 ? description : $"FX Revaluation: {fromCurrency} @ {newRate}", $"REVAL-{fromCurrency}");
        entry.AddLine(tenantId, cashAccount.Id, cashAccount.AccountCode, cashAccount.Name, $"FX Revaluation {fromCurrency}", 0m, 0m);
        entry.AddLine(tenantId, fxGains.Id, fxGains.AccountCode, fxGains.Name, $"FX Gain/Loss {fromCurrency}@{newRate}", 0m, 0m);
        _db.JournalEntries.Add(entry);
        await _db.SaveChangesAsync(ct);
        return entry.Id;
    }

    // ── Asset Depreciation Auto-Post ───────────────────────────────────────────

    public async Task<Guid> PostAssetDepreciationJournal(Guid tenantId, Guid assetId, string assetName, decimal amount, DateTime periodDate, CancellationToken ct)
    {
        var accounts = await _db.Accounts.Where(a => a.IsActive).ToListAsync(ct);
        var deprExpense = accounts.FirstOrDefault(a => a.Type == "Expense" && (a.Name.Contains("Depreciation") || a.Name.Contains("Depr")))
            ?? accounts.FirstOrDefault(a => a.Type == "Expense");
        var accumDepr = accounts.FirstOrDefault(a => a.Type == "Asset" && (a.Name.Contains("Accumulated") || a.Name.Contains("Depr")))
            ?? accounts.FirstOrDefault(a => a.Type == "Asset");

        if (deprExpense is null || accumDepr is null)
            throw new InvalidOperationException("Required accounts (Expense, Asset) not found in chart of accounts.");

        var seq = (await _db.JournalEntries.CountAsync(ct)) + 1;
        var entryNumber = $"JE-{seq:D6}";
        var entry = JournalEntry.Create(tenantId, entryNumber, periodDate,
            $"Depreciation: {assetName}", $"ASSET-{assetId:N}");
        entry.AddLine(tenantId, deprExpense.Id, deprExpense.AccountCode, deprExpense.Name, "Depreciation charge", amount, 0m);
        entry.AddLine(tenantId, accumDepr.Id, accumDepr.AccountCode, accumDepr.Name, "Accumulated depreciation", 0m, amount);
        _db.JournalEntries.Add(entry);
        entry.Post();
        foreach (var line in entry.Lines)
        {
            var account = await _db.Accounts.FindAsync([line.AccountId], ct);
            account?.AdjustBalance(line.Debit, line.Credit);
        }
        await _db.SaveChangesAsync(ct);
        return entry.Id;
    }
}
