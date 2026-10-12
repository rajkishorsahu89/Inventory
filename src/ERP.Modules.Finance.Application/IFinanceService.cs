namespace ERP.Modules.Finance.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record AccountDto(Guid Id, string AccountCode, string Name, string Type, string? Description, bool IsActive, decimal Balance, DateTime CreatedAt);

public record JournalEntryLineDto(Guid Id, Guid AccountId, string AccountCode, string AccountName, string? Description, decimal Debit, decimal Credit);

public record JournalEntryDto(Guid Id, string EntryNumber, DateTime EntryDate, string Description, string? Reference, string Status, decimal TotalDebit, decimal TotalCredit, DateTime CreatedAt, IReadOnlyList<JournalEntryLineDto> Lines);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateAccountRequest(string AccountCode, string Name, string Type, string? Description);
public record UpdateAccountRequest(string AccountCode, string Name, string Type, string? Description);

public record CreateJournalEntryLineRequest(Guid AccountId, string AccountCode, string AccountName, string? Description, decimal Debit, decimal Credit);
public record CreateJournalEntryRequest(DateTime EntryDate, string Description, string? Reference, List<CreateJournalEntryLineRequest> Lines);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IFinanceService
{
    Task<IReadOnlyList<AccountDto>> GetAccounts(CancellationToken ct);
    Task<Guid> CreateAccount(Guid tenantId, CreateAccountRequest request, CancellationToken ct);
    Task UpdateAccount(Guid id, UpdateAccountRequest request, CancellationToken ct);
    Task ToggleAccount(Guid id, CancellationToken ct);

    Task<IReadOnlyList<JournalEntryDto>> GetJournalEntries(CancellationToken ct);
    Task<JournalEntryDto?> GetJournalEntry(Guid id, CancellationToken ct);
    Task<Guid> CreateJournalEntry(Guid tenantId, CreateJournalEntryRequest request, CancellationToken ct);
    Task PostJournalEntry(Guid id, CancellationToken ct);
}
