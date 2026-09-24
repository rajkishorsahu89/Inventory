using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.ReassignOpportunity;

public class ReassignOpportunityCommandHandler : IRequestHandler<ReassignOpportunityCommand>
{
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReassignOpportunityCommandHandler(IOpportunityRepository opportunityRepository, IUnitOfWork unitOfWork)
    {
        _opportunityRepository = opportunityRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReassignOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await _opportunityRepository.GetById(request.OpportunityId, cancellationToken)
            ?? throw new DomainException("Opportunity not found.");

        opportunity.Reassign(request.NewOwnerId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
