namespace ERP.Modules.Crm.Application.Conversations;

public record ConversationDto(
    Guid Id,
    string Channel,
    string Status,
    string ExternalId,
    string ContactName,
    Guid? LeadId,
    Guid? ContactId,
    DateTime CreatedAt,
    DateTime LastMessageAt,
    int UnreadCount,
    string LastMessagePreview,
    Guid? AssignedAgentId,
    string? AssignedAgentName);

public record MessageDto(
    Guid Id,
    string Direction,
    string Body,
    string SenderName,
    DateTime SentAt);

public record ConversationDetailDto(
    Guid Id,
    string Channel,
    string Status,
    string ExternalId,
    string ContactName,
    Guid? LeadId,
    Guid? ContactId,
    DateTime CreatedAt,
    DateTime LastMessageAt,
    int UnreadCount,
    IReadOnlyList<MessageDto> Messages,
    Guid? AssignedAgentId,
    string? AssignedAgentName);
