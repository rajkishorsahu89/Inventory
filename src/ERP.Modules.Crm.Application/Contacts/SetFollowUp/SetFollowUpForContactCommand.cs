using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Contacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.SetFollowUp;

public record SetFollowUpForContactCommand(Guid ContactId, DateTime? FollowUpAt) : IRequest;

public class SetFollowUpForContactCommandHandler : IRequestHandler<SetFollowUpForContactCommand>
{
    private readonly IContactRepository _contacts;
    private readonly IUnitOfWork _uow;

    public SetFollowUpForContactCommandHandler(IContactRepository contacts, IUnitOfWork uow)
    {
        _contacts = contacts;
        _uow = uow;
    }

    public async Task Handle(SetFollowUpForContactCommand request, CancellationToken ct)
    {
        var contact = await _contacts.GetById(request.ContactId, ct)
            ?? throw new DomainException("Contact not found.");
        contact.SetFollowUp(request.FollowUpAt);
        await _uow.SaveChangesAsync(ct);
    }
}
