using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Leads.CreateLead;

public class CreateLeadCommandHandler : IRequestHandler<CreateLeadCommand, Guid>
{
    private readonly ILeadRepository _leadRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUnitOfWork _unitOfWork;

    public CreateLeadCommandHandler(
        ILeadRepository leadRepository, ITenantContext tenantContext, ICurrentUserContext currentUserContext, IUnitOfWork unitOfWork)
    {
        _leadRepository = leadRepository;
        _tenantContext = tenantContext;
        _currentUserContext = currentUserContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(CreateLeadCommand request, CancellationToken cancellationToken)
    {
        // Auto-assigned to whoever creates it — the common case (a salesperson
        // adding their own lead), and still reassignable afterward via Reassign.
        var lead = Lead.Create(
            _tenantContext.TenantId, request.FirstName, request.LastName, request.Company, request.Email, request.Phone, request.Source,
            _currentUserContext.UserId, request.CampaignName);

        await _leadRepository.Add(lead, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return lead.Id;
    }
}
