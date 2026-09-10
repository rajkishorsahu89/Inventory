using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.GetContacts;

public class GetContactsQueryHandler : IRequestHandler<GetContactsQuery, IReadOnlyList<ContactDto>>
{
    private readonly IContactReadService _contactReadService;

    public GetContactsQueryHandler(IContactReadService contactReadService)
    {
        _contactReadService = contactReadService;
    }

    public Task<IReadOnlyList<ContactDto>> Handle(GetContactsQuery request, CancellationToken cancellationToken)
        => _contactReadService.GetAll(cancellationToken);
}
