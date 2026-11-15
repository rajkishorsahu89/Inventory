using ERP.Modules.Crm.Domain.Contacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.BulkDeactivateContacts;

public record BulkDeactivateContactsCommand(IReadOnlyList<Guid> ContactIds) : IRequest<int>;

public class BulkDeactivateContactsCommandHandler : IRequestHandler<BulkDeactivateContactsCommand, int>
{
    private readonly IContactRepository _repo;
    private readonly IUnitOfWork _uow;

    public BulkDeactivateContactsCommandHandler(IContactRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task<int> Handle(BulkDeactivateContactsCommand request, CancellationToken cancellationToken)
    {
        var contacts = await _repo.GetByIds(request.ContactIds, cancellationToken);
        int count = 0;
        foreach (var contact in contacts)
        {
            if (!contact.IsActive) continue;
            contact.Deactivate();
            count++;
        }
        if (count > 0) await _uow.SaveChangesAsync(cancellationToken);
        return count;
    }
}
