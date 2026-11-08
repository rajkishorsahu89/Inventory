using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Email;

public class EmailAccountService : IEmailAccountService
{
    private readonly PlatformDbContext _db;

    public EmailAccountService(PlatformDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EmailAccountDto>> GetAll(Guid tenantId, CancellationToken cancellationToken)
        => await _db.EmailAccounts.AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .OrderByDescending(a => a.IsDefaultOutgoing).ThenBy(a => a.CreatedAt)
            .Select(a => new EmailAccountDto(
                a.Id, a.Name, a.FromDisplayName, a.IsDefaultOutgoing, a.Service, a.Domain, a.EnableIncoming, a.EnableOutgoing, a.CreatedAt))
            .ToListAsync(cancellationToken);

    // The first account created for a tenant becomes the default automatically
    // — there's otherwise no way to have a default at all until an admin
    // explicitly visits this page a second time.
    public async Task<Guid> Create(
        Guid tenantId, string name, string fromDisplayName, string? service, string? domain,
        bool enableIncoming, bool enableOutgoing, CancellationToken cancellationToken)
    {
        var isFirst = !await _db.EmailAccounts.AnyAsync(a => a.TenantId == tenantId, cancellationToken);
        var account = EmailAccount.Create(tenantId, name, fromDisplayName, isFirst, service, domain, enableIncoming, enableOutgoing);
        _db.EmailAccounts.Add(account);
        await _db.SaveChangesAsync(cancellationToken);
        return account.Id;
    }

    public async Task Update(
        Guid tenantId, Guid id, string name, string fromDisplayName, string? service, string? domain,
        bool enableIncoming, bool enableOutgoing, CancellationToken cancellationToken)
    {
        var account = await _db.EmailAccounts.SingleOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken)
            ?? throw new DomainException("Email account not found.");

        account.Update(name, fromDisplayName, service, domain, enableIncoming, enableOutgoing);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetDefault(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var accounts = await _db.EmailAccounts.Where(a => a.TenantId == tenantId).ToListAsync(cancellationToken);
        var target = accounts.SingleOrDefault(a => a.Id == id)
            ?? throw new DomainException("Email account not found.");

        foreach (var account in accounts.Where(a => a.IsDefaultOutgoing && a.Id != id))
            account.ClearDefault();

        target.SetAsDefault();
        await _db.SaveChangesAsync(cancellationToken);
    }

    // Deleting the default hands the default to the next-oldest remaining
    // account (if any) — a tenant that has accounts should never end up with
    // none of them marked default just because the original was removed.
    public async Task Delete(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var account = await _db.EmailAccounts.SingleOrDefaultAsync(a => a.Id == id && a.TenantId == tenantId, cancellationToken);
        if (account is null) return;

        var wasDefault = account.IsDefaultOutgoing;
        _db.EmailAccounts.Remove(account);

        if (wasDefault)
        {
            var next = await _db.EmailAccounts
                .Where(a => a.TenantId == tenantId && a.Id != id)
                .OrderBy(a => a.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
            next?.SetAsDefault();
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
