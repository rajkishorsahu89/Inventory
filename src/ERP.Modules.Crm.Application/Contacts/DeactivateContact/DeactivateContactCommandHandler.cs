using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Contacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.DeactivateContact;

public class DeactivateContactCommandHandler : IRequestHandler<DeactivateContactCommand>
{
    private readonly IContactRepository _contactRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateContactCommandHandler(IContactRepository contactRepository, IUnitOfWork unitOfWork)
    {
        _contactRepository = contactRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeactivateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _contactRepository.GetById(request.ContactId, cancellationToken)
            ?? throw new DomainException("Contact not found.");

        contact.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
