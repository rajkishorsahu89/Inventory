using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.Opportunities;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.LogActivity;

public class LogActivityCommandHandler : IRequestHandler<LogActivityCommand, Guid>
{
    private readonly IOpportunityRepository _opportunityRepository;
    private readonly IActivityRepository _activityRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public LogActivityCommandHandler(
        IOpportunityRepository opportunityRepository, IActivityRepository activityRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _opportunityRepository = opportunityRepository;
        _activityRepository = activityRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(LogActivityCommand request, CancellationToken cancellationToken)
    {
        _ = await _opportunityRepository.GetById(request.OpportunityId, cancellationToken)
            ?? throw new DomainException("Opportunity not found.");

        var activity = CrmActivity.Create(_tenantContext.TenantId, request.OpportunityId, request.Type, request.Notes, request.OccurredAt, request.AuthorId);

        await _activityRepository.Add(activity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return activity.Id;
    }
}
