using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.MarkOpportunityWon;

public class MarkOpportunityWonCommandHandler : IRequestHandler<MarkOpportunityWonCommand>
{
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MarkOpportunityWonCommandHandler(IOpportunityRepository opportunityRepository, IUnitOfWork unitOfWork)
    {
        _opportunityRepository = opportunityRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(MarkOpportunityWonCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await _opportunityRepository.GetById(request.OpportunityId, cancellationToken)
            ?? throw new DomainException("Opportunity not found.");

        opportunity.MarkWon();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
