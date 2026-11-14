using ERP.Modules.Crm.Domain.InboxSettings;
using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SendMessage;

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, MessageDto>
{
    private readonly ERP.Modules.Crm.Domain.Conversations.IConversationRepository _repo;
    private readonly IMessageDeliveryService _delivery;
    private readonly IWhatsAppTemplateRepository _templates;
    private readonly IUnitOfWork _uow;

    public SendMessageCommandHandler(
        ERP.Modules.Crm.Domain.Conversations.IConversationRepository repo,
        IMessageDeliveryService delivery,
        IWhatsAppTemplateRepository templates,
        IUnitOfWork uow)
    {
        _repo = repo;
        _delivery = delivery;
        _templates = templates;
        _uow = uow;
    }

    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new ERP.BuildingBlocks.Domain.DomainException("Conversation not found.");

        string body = request.Body;
        string? templateName = null;
        string? templateLanguage = null;

        // Resolve template body for display and delivery
        if (request.TemplateId.HasValue)
        {
            var tpl = await _templates.GetByIdAsync(request.TemplateId.Value, cancellationToken)
                ?? throw new ERP.BuildingBlocks.Domain.DomainException("Template not found.");
            body = string.IsNullOrWhiteSpace(request.Body) ? tpl.BodyText : request.Body;
            templateName = tpl.Name;
            templateLanguage = tpl.Language;
        }

        var msg = request.IsNote
            ? conversation.AddNote(body, request.AgentName)
            : conversation.AddOutbound(body, request.AgentName, request.AttachmentUrl, request.AttachmentType);

        _repo.AddMessage(msg);
        await _uow.SaveChangesAsync(cancellationToken);

        string? deliveryError = null;

        // Notes are never delivered to the customer
        if (!request.IsNote)
        {
            var (externalId, error) = await _delivery.DeliverAsync(
                conversation.Channel,
                conversation.ExternalId,
                body,
                conversation.TenantId,
                request.AttachmentUrl,
                request.AttachmentType,
                templateName,
                templateLanguage,
                CancellationToken.None);

            deliveryError = error;

            if (!string.IsNullOrWhiteSpace(externalId))
            {
                msg.SetExternalMessageId(externalId);
                await _uow.SaveChangesAsync(CancellationToken.None);
            }
        }

        return new MessageDto(msg.Id, msg.Direction.ToString(), msg.Body, msg.SenderName, msg.SentAt,
            msg.AttachmentUrl, msg.AttachmentType, msg.IsNote, msg.DeliveryStatus.ToString(), deliveryError);
    }
}
