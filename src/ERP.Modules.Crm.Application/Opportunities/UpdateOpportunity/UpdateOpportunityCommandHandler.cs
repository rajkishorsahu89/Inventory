using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Opportunities.UpdateOpportunity;

public class UpdateOpportunityCommandHandler : IRequestHandler<UpdateOpportunityCommand>
{
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateOpportunityCommandHandler(IOpportunityRepository opportunityRepository, IUnitOfWork unitOfWork)
    {
        _opportunityRepository = opportunityRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await _opportunityRepository.GetById(request.OpportunityId, cancellationToken)
            ?? throw new DomainException("Opportunity not found.");

        opportunity.Update(request.Title, request.EstimatedValue, request.ExpectedCloseDate);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
