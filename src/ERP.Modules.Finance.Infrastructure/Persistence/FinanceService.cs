using ERP.Modules.Finance.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence;

public class FinanceService : IFinanceService
{
    private readonly FinanceDbContext _db;

    public FinanceService(FinanceDbContext db) => _db = db;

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

    // ── Mappers ───────────────────────────────────────────────────────────────

    private static AccountDto ToDto(Account a)
        => new(a.Id, a.AccountCode, a.Name, a.Type, a.Description, a.IsActive, a.Balance, a.CreatedAt);

    private static JournalEntryDto ToDto(JournalEntry j)
        => new(j.Id, j.EntryNumber, j.EntryDate, j.Description, j.Reference, j.Status,
            j.TotalDebit, j.TotalCredit, j.CreatedAt,
            j.Lines.Select(l => new JournalEntryLineDto(l.Id, l.AccountId, l.AccountCode, l.AccountName, l.Description, l.Debit, l.Credit)).ToList());
}
