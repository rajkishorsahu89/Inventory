using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Contacts;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.CreateOpportunity;

public class CreateOpportunityCommandHandler : IRequestHandler<CreateOpportunityCommand, Guid>
{
    private readonly IContactRepository _contactRepository;
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateOpportunityCommandHandler(
        IContactRepository contactRepository, IOpportunityRepository opportunityRepository, ITenantContext tenantContext,
        ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _contactRepository = contactRepository;
        _opportunityRepository = opportunityRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateOpportunityCommand request, CancellationToken cancellationToken)
    {
        _ = await _contactRepository.GetById(request.ContactId, cancellationToken)
            ?? throw new DomainException("Contact not found.");

        // Auto-assigned to whoever creates it — same reasoning as CreateLeadCommandHandler.
        var opportunity = Opportunity.Create(
            _tenantContext.TenantId, request.ContactId, request.Title, request.EstimatedValue, request.ExpectedCloseDate,
            _currentUserContext.UserId);

        await _opportunityRepository.Add(opportunity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return opportunity.Id;
    }
}
