using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Contacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.ActivateContact;

public class ActivateContactCommandHandler : IRequestHandler<ActivateContactCommand>
{
    private readonly IContactRepository _contactRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ActivateContactCommandHandler(IContactRepository contactRepository, IUnitOfWork unitOfWork)
    {
        _contactRepository = contactRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ActivateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _contactRepository.GetById(request.ContactId, cancellationToken)
            ?? throw new DomainException("Contact not found.");

        contact.Activate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
