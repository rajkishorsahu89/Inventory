using MediatR;

namespace ERP.Modules.Crm.Application.Conversations.SnoozeConversation;

public record SnoozeConversationCommand(Guid ConversationId, DateTime? Until) : IRequest;
