using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Contacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Contacts.UpdateContact;

public class UpdateContactCommandHandler : IRequestHandler<UpdateContactCommand>
{
    private readonly IContactRepository _contactRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateContactCommandHandler(IContactRepository contactRepository, IUnitOfWork unitOfWork)
    {
        _contactRepository = contactRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _contactRepository.GetById(request.ContactId, cancellationToken)
            ?? throw new DomainException("Contact not found.");

        contact.Update(request.FirstName, request.LastName, request.Email, request.Phone, request.CompanyName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
