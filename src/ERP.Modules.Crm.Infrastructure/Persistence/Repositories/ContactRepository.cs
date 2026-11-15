using ERP.Modules.Crm.Domain.Contacts;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class ContactRepository : IContactRepository
{
    private readonly CrmDbContext _db;

    public ContactRepository(CrmDbContext db)
    {
        _db = db;
    }

    public Task<Contact?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Contacts.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Contact>> GetByIds(IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var idList = ids.ToList();
        return await _db.Contacts.Where(c => idList.Contains(c.Id)).ToListAsync(cancellationToken);
    }

    public Task Add(Contact contact, CancellationToken cancellationToken)
    {
        _db.Contacts.Add(contact);
        return Task.CompletedTask;
    }
}
