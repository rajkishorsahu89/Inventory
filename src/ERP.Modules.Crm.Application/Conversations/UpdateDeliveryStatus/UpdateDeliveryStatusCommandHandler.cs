using ERP.Modules.Crm.Domain.Broadcast;
using ERP.Modules.Crm.Domain.Conversations;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.UpdateDeliveryStatus;

public class UpdateDeliveryStatusCommandHandler : IRequestHandler<UpdateDeliveryStatusCommand>
{
    private readonly IConversationRepository _repo;
    private readonly IBroadcastRepository _broadcastRepo;
    private readonly IUnitOfWork _uow;

    public UpdateDeliveryStatusCommandHandler(
        IConversationRepository repo,
        IBroadcastRepository broadcastRepo,
        IUnitOfWork uow)
    {
        _repo = repo;
        _broadcastRepo = broadcastRepo;
        _uow = uow;
    }

    public async Task Handle(UpdateDeliveryStatusCommand request, CancellationToken cancellationToken)
    {
        // Update conversation message delivery status
        var msg = await _repo.GetMessageByExternalIdAsync(request.ExternalMessageId, cancellationToken);
        if (msg is not null)
        {
            if (request.Status == "delivered") msg.MarkDelivered();
            else if (request.Status == "read") msg.MarkRead();
        }

        // Also update broadcast recipient delivery status
        var (campaign, recipient) = await _broadcastRepo.GetRecipientByMetaMessageIdAsync(request.ExternalMessageId, cancellationToken);
        if (recipient is not null && campaign is not null)
        {
            if (request.Status == "delivered")
            {
                var wasUndelivered = recipient.DeliveredAt is null;
                recipient.MarkDelivered();
                if (wasUndelivered) campaign.RecordDelivered();
            }
            else if (request.Status == "read")
            {
                var wasUnread = recipient.ReadAt is null;
                var wasUndelivered = recipient.DeliveredAt is null;
                recipient.MarkRead();
                if (wasUndelivered) campaign.RecordDelivered();
                if (wasUnread) campaign.RecordRead();
            }
            else if (request.Status == "failed" && IsOptOutErrorCode(request.ErrorCode))
            {
                recipient.MarkOptedOut();
            }
        }

        await _uow.SaveChangesAsync(cancellationToken);
    }

    // Meta error codes that indicate the user has blocked or opted out
    private static bool IsOptOutErrorCode(int? code) => code is 131026 or 131047 or 131056;
}
