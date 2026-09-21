using ERP.Modules.Crm.Application.Contacts.GetContacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.GetContact;

public class GetContactQueryHandler : IRequestHandler<GetContactQuery, ContactDto?>
{
    private readonly IContactReadService _contactReadService;

    public GetContactQueryHandler(IContactReadService contactReadService)
    {
        _contactReadService = contactReadService;
    }

    public Task<ContactDto?> Handle(GetContactQuery request, CancellationToken cancellationToken)
        => _contactReadService.GetById(request.Id, cancellationToken);
}
