using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.MarkOpportunityLost;

public class MarkOpportunityLostCommandHandler : IRequestHandler<MarkOpportunityLostCommand>
{
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MarkOpportunityLostCommandHandler(IOpportunityRepository opportunityRepository, IUnitOfWork unitOfWork)
    {
        _opportunityRepository = opportunityRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(MarkOpportunityLostCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await _opportunityRepository.GetById(request.OpportunityId, cancellationToken)
            ?? throw new DomainException("Opportunity not found.");

        opportunity.MarkLost();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
