using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Contacts;
using ERP.Modules.Crm.Domain.Leads;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.ConvertLead;

// The one place a Lead turns into real, ongoing CRM records — a Contact (the
// person) and an Opportunity (the deal), created together so a converted lead is
// never left as a contact with nothing to track, or an opportunity with no one
// attached to it.
public class ConvertLeadCommandHandler : IRequestHandler<ConvertLeadCommand, ConvertLeadResult>
{
    private readonly ILeadRepository _leadRepository;
    private readonly IContactRepository _contactRepository;
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public ConvertLeadCommandHandler(
        ILeadRepository leadRepository,
        IContactRepository contactRepository,
        IOpportunityRepository opportunityRepository,
        ITenantContext tenantContext,
        IUnitOfWork unitOfWork)
    {
        _leadRepository = leadRepository;
        _contactRepository = contactRepository;
        _opportunityRepository = opportunityRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<ConvertLeadResult> Handle(ConvertLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await _leadRepository.GetById(request.LeadId, cancellationToken)
            ?? throw new DomainException("Lead not found.");

        // Throws if the lead isn't Qualified — enforced by the aggregate itself,
        // not duplicated here.
        lead.MarkConverted();

        var contact = Contact.Create(
            _tenantContext.TenantId, lead.FirstName, lead.LastName, lead.Email, lead.Phone, lead.Company, lead.Id);
        await _contactRepository.Add(contact, cancellationToken);

        // Inherits the lead's owner — the salesperson who worked the lead keeps
        // the deal by default, even though the "Convert" click itself might be
        // done by someone else (e.g. a manager tidying up the pipeline).
        var opportunity = Opportunity.Create(
            _tenantContext.TenantId, contact.Id, request.OpportunityTitle, request.EstimatedValue, request.ExpectedCloseDate,
            lead.OwnerId);
        await _opportunityRepository.Add(opportunity, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ConvertLeadResult(contact.Id, opportunity.Id);
    }
}
