using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.Leads;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.LogActivityForLead;

public class LogActivityForLeadCommandHandler : IRequestHandler<LogActivityForLeadCommand, Guid>
{
    private readonly ILeadRepository _leadRepository;
    private readonly IActivityRepository _activityRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public LogActivityForLeadCommandHandler(
        ILeadRepository leadRepository, IActivityRepository activityRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _leadRepository = leadRepository;
        _activityRepository = activityRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(LogActivityForLeadCommand request, CancellationToken cancellationToken)
    {
        _ = await _leadRepository.GetById(request.LeadId, cancellationToken)
            ?? throw new DomainException("Lead not found.");

        var activity = CrmActivity.CreateForLead(
            _tenantContext.TenantId, request.LeadId, request.Type, request.Notes, request.OccurredAt, request.Subject, request.AuthorId);

        await _activityRepository.Add(activity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return activity.Id;
    }
}
