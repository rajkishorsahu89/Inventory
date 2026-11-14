namespace ERP.Modules.Crm.Application.Conversations;

public record ConversationLabelDto(Guid Id, string Name, string Color);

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
    string? AssignedAgentName,
    DateTime? LastInboundAt = null,
    IReadOnlyList<ConversationLabelDto>? Labels = null,
    int? CsatScore = null,
    DateTime? SnoozeUntil = null);

public record MessageDto(
    Guid Id,
    string Direction,
    string Body,
    string SenderName,
    DateTime SentAt,
    string? AttachmentUrl = null,
    string? AttachmentType = null,
    bool IsNote = false,
    string DeliveryStatus = "Sent",
    string? DeliveryError = null);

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
    string? AssignedAgentName,
    IReadOnlyList<ConversationLabelDto>? Labels = null,
    int? CsatScore = null,
    DateTime? SnoozeUntil = null);

public record MessageSearchResultDto(
    Guid ConversationId,
    string ContactName,
    string Channel,
    Guid MessageId,
    string Body,
    DateTime SentAt,
    string SenderName,
    string Direction);

public record AgentDto(Guid Id, string Name, string Email);
