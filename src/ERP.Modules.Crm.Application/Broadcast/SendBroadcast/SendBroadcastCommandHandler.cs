using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Application.WhatsAppTemplates.GetWhatsAppTemplates;
using ERP.Modules.Crm.Domain.Broadcast;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Modules.Crm.Domain.InboxSettings;
using MediatR;

namespace ERP.Modules.Crm.Application.Broadcast.SendBroadcast;

public class SendBroadcastCommandHandler : IRequestHandler<SendBroadcastCommand>
{
    private readonly IBroadcastRepository _repo;
    private readonly IWhatsAppTemplateRepository _templateRepo;
    private readonly IMessageDeliveryService _delivery;
    private readonly IUnitOfWork _uow;

    public SendBroadcastCommandHandler(
        IBroadcastRepository repo,
        IWhatsAppTemplateRepository templateRepo,
        IMessageDeliveryService delivery,
        IUnitOfWork uow)
    {
        _repo = repo;
        _templateRepo = templateRepo;
        _delivery = delivery;
        _uow = uow;
    }

    public async Task Handle(SendBroadcastCommand request, CancellationToken ct)
    {
        var campaign = await _repo.GetByIdAsync(request.BroadcastId, ct)
            ?? throw new InvalidOperationException("Broadcast not found.");

        if (campaign.Status != BroadcastStatus.Draft)
            throw new InvalidOperationException($"Broadcast is already {campaign.Status}.");

        var template = await _templateRepo.GetByIdAsync(campaign.TemplateId, ct)
            ?? throw new InvalidOperationException("Template not found.");

        if (string.IsNullOrWhiteSpace(template.MetaTemplateId))
            throw new InvalidOperationException("Template has not been synced from Meta. Only Meta-approved templates can be used for broadcasting.");

        campaign.MarkSending();
        await _uow.SaveChangesAsync(ct);

        var recipients = await _repo.GetPendingRecipientsAsync(campaign.Id, ct);
        var channel = Enum.Parse<Channel>(campaign.Channel);

        foreach (var recipient in recipients)
        {
            var (externalId, error) = await _delivery.DeliverAsync(
                channel,
                recipient.Phone,
                template.BodyText,
                campaign.TenantId,
                null, null,
                template.Name,
                template.Language,
                ct);

            if (error is null) { recipient.MarkSent(externalId); campaign.RecordSent(); }
            else { recipient.MarkFailed(error); campaign.RecordFailed(); }

            // Save progress in batches to avoid long transactions
            if ((campaign.SentCount + campaign.FailedCount) % 10 == 0)
                await _uow.SaveChangesAsync(ct);

            // Respect WhatsApp rate limits (80 msg/sec max on Cloud API)
            await Task.Delay(15, ct);
        }

        campaign.MarkCompleted();
        await _uow.SaveChangesAsync(ct);
    }
}
