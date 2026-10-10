using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.UpdateDeliveryStatus;

public record UpdateDeliveryStatusCommand(
    string ExternalMessageId,
    string Status) : IRequest;
