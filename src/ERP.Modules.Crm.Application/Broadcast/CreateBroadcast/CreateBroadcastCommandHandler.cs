using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.CreateBroadcast;

public class CreateBroadcastCommandHandler : IRequestHandler<CreateBroadcastCommand, Guid>
{
    private readonly IBroadcastRepository _repo;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _uow;

    public CreateBroadcastCommandHandler(IBroadcastRepository repo, ITenantContext tenant, IUnitOfWork uow)
    {
        _repo = repo;
        _tenant = tenant;
        _uow = uow;
    }

    public async Task<Guid> Handle(CreateBroadcastCommand request, CancellationToken ct)
    {
        var campaign = BroadcastCampaign.Create(
            _tenant.TenantId, request.Name, request.Channel,
            request.TemplateId, request.TemplateName, request.Recipients.Count);

        if (request.ScheduledAt.HasValue)
            campaign.Schedule(request.ScheduledAt.Value);

        await _repo.AddAsync(campaign, ct);

        var recipients = request.Recipients
            .Select(r => BroadcastRecipient.Create(_tenant.TenantId, campaign.Id, r.Phone, r.ContactName, r.ContactId))
            .ToList();

        await _repo.AddRecipientsAsync(recipients, ct);
        await _uow.SaveChangesAsync(ct);

        return campaign.Id;
    }
}
