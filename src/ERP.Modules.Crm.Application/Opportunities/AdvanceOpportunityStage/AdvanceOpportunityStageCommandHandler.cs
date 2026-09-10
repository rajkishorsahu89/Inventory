using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.AdvanceOpportunityStage;

public class AdvanceOpportunityStageCommandHandler : IRequestHandler<AdvanceOpportunityStageCommand>
{
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AdvanceOpportunityStageCommandHandler(IOpportunityRepository opportunityRepository, IUnitOfWork unitOfWork)
    {
        _opportunityRepository = opportunityRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(AdvanceOpportunityStageCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await _opportunityRepository.GetById(request.OpportunityId, cancellationToken)
            ?? throw new DomainException("Opportunity not found.");

        opportunity.AdvanceStage();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
