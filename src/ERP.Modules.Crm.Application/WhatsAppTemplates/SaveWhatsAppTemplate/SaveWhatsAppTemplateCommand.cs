using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.SaveWhatsAppTemplate;

public record SaveWhatsAppTemplateCommand(
    Guid? Id,
    string Channel,
    string Name,
    string Language,
    string Category,
    string BodyText,
    bool IsActive = true) : IRequest<WhatsAppTemplateDto>;
