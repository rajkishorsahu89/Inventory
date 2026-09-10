using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Contacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.CreateContact;

public class CreateContactCommandHandler : IRequestHandler<CreateContactCommand, Guid>
{
    private readonly IContactRepository _contactRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateContactCommandHandler(IContactRepository contactRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _contactRepository = contactRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = Contact.Create(
            _tenantContext.TenantId, request.FirstName, request.LastName, request.Email, request.Phone, request.CompanyName, leadId: null);

        await _contactRepository.Add(contact, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return contact.Id;
    }
}
