using ERP.Modules.Crm.Application.Contacts.GetContacts;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence;

public class ContactReadService : IContactReadService
{
    private readonly CrmDbContext _db;

    public ContactReadService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ContactDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Contacts
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ContactDto(
                c.Id, c.FirstName, c.LastName, c.Email, c.Phone, c.CompanyName, c.LeadId, c.CreatedAt, c.IsActive, c.FollowUpAt))
            .ToListAsync(cancellationToken);

    public Task<ContactDto?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Contacts
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ContactDto(
                c.Id, c.FirstName, c.LastName, c.Email, c.Phone, c.CompanyName, c.LeadId, c.CreatedAt, c.IsActive, c.FollowUpAt))
            .SingleOrDefaultAsync(cancellationToken);
}
