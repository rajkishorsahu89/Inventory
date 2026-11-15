using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Activities;
using ERP.Modules.Crm.Domain.Contacts;
using MediatR;

namespace ERP.Modules.Crm.Application.Activities.LogActivityForContact;

public class LogActivityForContactCommandHandler : IRequestHandler<LogActivityForContactCommand, Guid>
{
    private readonly IContactRepository _contactRepository;
    private readonly IActivityRepository _activityRepository;
    private readonly ITenantContext _tenantContext;
    private readonly IUnitOfWork _unitOfWork;

    public LogActivityForContactCommandHandler(
        IContactRepository contactRepository, IActivityRepository activityRepository, ITenantContext tenantContext, IUnitOfWork unitOfWork)
    {
        _contactRepository = contactRepository;
        _activityRepository = activityRepository;
        _tenantContext = tenantContext;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(LogActivityForContactCommand request, CancellationToken cancellationToken)
    {
        _ = await _contactRepository.GetById(request.ContactId, cancellationToken)
            ?? throw new DomainException("Contact not found.");

        var activity = CrmActivity.CreateForContact(
            _tenantContext.TenantId, request.ContactId, request.Type, request.Notes, request.OccurredAt, request.Subject, request.AuthorId);

        await _activityRepository.Add(activity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return activity.Id;
    }
}
