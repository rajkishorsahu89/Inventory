namespace ERP.Modules.Crm.Application.WhatsAppTemplates;

public record WhatsAppTemplateDto(
    Guid Id,
    string Channel,
    string Name,
    string Language,
    string Category,
    string BodyText,
    bool IsActive,
    string? MetaTemplateId = null,
    string[]? QuickReplyButtons = null,
    DateTime? LastSyncedAt = null);
