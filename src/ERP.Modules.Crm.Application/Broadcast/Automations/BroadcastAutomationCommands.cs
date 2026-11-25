using ERP.BuildingBlocks.Domain;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Domain.Broadcast;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.Automations;

// ── Queries ──────────────────────────────────────────────────────────────────

public record GetBroadcastAutomationsQuery : IRequest<IReadOnlyList<BroadcastAutomationDto>>;

public class GetBroadcastAutomationsQueryHandler : IRequestHandler<GetBroadcastAutomationsQuery, IReadOnlyList<BroadcastAutomationDto>>
{
    private readonly IBroadcastAutomationRepository _repo;
    public GetBroadcastAutomationsQueryHandler(IBroadcastAutomationRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<BroadcastAutomationDto>> Handle(GetBroadcastAutomationsQuery request, CancellationToken ct)
    {
        var list = await _repo.GetAllAsync(ct);
        return list.Select(Map).ToList();
    }

    internal static BroadcastAutomationDto Map(BroadcastAutomation a) => new(
        a.Id, a.Name, a.Channel, a.TriggerEvent.ToString(), a.TemplateId, a.TemplateName,
        a.AgentScript, a.IsActive, a.TotalFired, a.LastFiredAt, a.CreatedAt);
}

// ── Commands ─────────────────────────────────────────────────────────────────

public record CreateBroadcastAutomationCommand(
    string Name,
    string Channel,
    string TriggerEvent,
    Guid TemplateId,
    string TemplateName,
    string? AgentScript) : IRequest<Guid>;

public class CreateBroadcastAutomationCommandHandler : IRequestHandler<CreateBroadcastAutomationCommand, Guid>
{
    private readonly IBroadcastAutomationRepository _repo;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _uow;

    public CreateBroadcastAutomationCommandHandler(IBroadcastAutomationRepository repo, ITenantContext tenant, IUnitOfWork uow)
    {
        _repo = repo; _tenant = tenant; _uow = uow;
    }

    public async Task<Guid> Handle(CreateBroadcastAutomationCommand request, CancellationToken ct)
    {
        if (!Enum.TryParse<AutomationTriggerEvent>(request.TriggerEvent, out var trigger))
            throw new DomainException($"Unknown trigger event: {request.TriggerEvent}");

        var automation = BroadcastAutomation.Create(_tenant.TenantId, request.Name, request.Channel, trigger, request.TemplateId, request.TemplateName, request.AgentScript);
        await _repo.AddAsync(automation, ct);
        await _uow.SaveChangesAsync(ct);
        return automation.Id;
    }
}

public record UpdateBroadcastAutomationCommand(
    Guid Id,
    string Name,
    string Channel,
    string TriggerEvent,
    Guid TemplateId,
    string TemplateName,
    string? AgentScript) : IRequest;

public class UpdateBroadcastAutomationCommandHandler : IRequestHandler<UpdateBroadcastAutomationCommand>
{
    private readonly IBroadcastAutomationRepository _repo;
    private readonly IUnitOfWork _uow;

    public UpdateBroadcastAutomationCommandHandler(IBroadcastAutomationRepository repo, IUnitOfWork uow)
    { _repo = repo; _uow = uow; }

    public async Task Handle(UpdateBroadcastAutomationCommand request, CancellationToken ct)
    {
        var a = await _repo.GetByIdAsync(request.Id, ct)
            ?? throw new DomainException("Automation not found.");
        if (!Enum.TryParse<AutomationTriggerEvent>(request.TriggerEvent, out var trigger))
            throw new DomainException($"Unknown trigger event: {request.TriggerEvent}");
        a.Update(request.Name, request.Channel, trigger, request.TemplateId, request.TemplateName, request.AgentScript);
        await _uow.SaveChangesAsync(ct);
    }
}

public record SetBroadcastAutomationActiveCommand(Guid Id, bool IsActive) : IRequest;

public class SetBroadcastAutomationActiveCommandHandler : IRequestHandler<SetBroadcastAutomationActiveCommand>
{
    private readonly IBroadcastAutomationRepository _repo;
    private readonly IUnitOfWork _uow;

    public SetBroadcastAutomationActiveCommandHandler(IBroadcastAutomationRepository repo, IUnitOfWork uow)
    { _repo = repo; _uow = uow; }

    public async Task Handle(SetBroadcastAutomationActiveCommand request, CancellationToken ct)
    {
        var a = await _repo.GetByIdAsync(request.Id, ct)
            ?? throw new DomainException("Automation not found.");
        a.SetActive(request.IsActive);
        await _uow.SaveChangesAsync(ct);
    }
}

public record DeleteBroadcastAutomationCommand(Guid Id) : IRequest;

public class DeleteBroadcastAutomationCommandHandler : IRequestHandler<DeleteBroadcastAutomationCommand>
{
    private readonly IBroadcastAutomationRepository _repo;
    private readonly IUnitOfWork _uow;

    public DeleteBroadcastAutomationCommandHandler(IBroadcastAutomationRepository repo, IUnitOfWork uow)
    { _repo = repo; _uow = uow; }

    public async Task Handle(DeleteBroadcastAutomationCommand request, CancellationToken ct)
    {
        await _repo.DeleteAsync(request.Id, ct);
        await _uow.SaveChangesAsync(ct);
    }
}

// ── Fire automation (called by background service / trigger handler) ──────────

public record FireBroadcastAutomationCommand(
    AutomationTriggerEvent TriggerEvent,
    string ContactPhone,
    string ContactName,
    Guid? ContactId) : IRequest;

public class FireBroadcastAutomationCommandHandler : IRequestHandler<FireBroadcastAutomationCommand>
{
    private readonly IBroadcastAutomationRepository _automationRepo;
    private readonly IBroadcastRepository _broadcastRepo;
    private readonly IMessageDeliveryService _delivery;
    private readonly ITenantContext _tenant;
    private readonly IUnitOfWork _uow;

    public FireBroadcastAutomationCommandHandler(
        IBroadcastAutomationRepository automationRepo,
        IBroadcastRepository broadcastRepo,
        IMessageDeliveryService delivery,
        ITenantContext tenant,
        IUnitOfWork uow)
    {
        _automationRepo = automationRepo; _broadcastRepo = broadcastRepo;
        _delivery = delivery; _tenant = tenant; _uow = uow;
    }

    public async Task Handle(FireBroadcastAutomationCommand request, CancellationToken ct)
    {
        var automations = await _automationRepo.GetActiveByTriggerAsync(request.TriggerEvent, ct);
        if (automations.Count == 0) return;

        foreach (var automation in automations)
        {
            var campaign = BroadcastCampaign.Create(
                _tenant.TenantId, $"{automation.Name} — {DateTime.UtcNow:yyyyMMdd}",
                automation.Channel, automation.TemplateId, automation.TemplateName, 1);
            await _broadcastRepo.AddAsync(campaign, ct);

            var recipient = BroadcastRecipient.Create(
                _tenant.TenantId, campaign.Id, request.ContactPhone, request.ContactName, request.ContactId);
            await _broadcastRepo.AddRecipientsAsync([recipient], ct);
            await _uow.SaveChangesAsync(ct);

            var (externalId, error) = await _delivery.DeliverAsync(
                ERP.Modules.Crm.Domain.Conversations.Channel.WhatsApp,
                request.ContactPhone,
                automation.TemplateName, // body will be resolved by delivery service from template
                _tenant.TenantId,
                null, null,
                automation.TemplateName,
                "en",
                ct);

            campaign.MarkSending();
            if (error is null) { recipient.MarkSent(externalId); campaign.RecordSent(); }
            else { recipient.MarkFailed(error); campaign.RecordFailed(); }
            campaign.MarkCompleted();
            automation.RecordFired();
            await _uow.SaveChangesAsync(ct);
        }
    }
}
