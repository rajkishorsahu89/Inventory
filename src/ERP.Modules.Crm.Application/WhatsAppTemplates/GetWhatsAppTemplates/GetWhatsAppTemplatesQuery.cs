using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.GetWhatsAppTemplates;

public record GetWhatsAppTemplatesQuery(string? Channel = null) : IRequest<IReadOnlyList<WhatsAppTemplateDto>>;
