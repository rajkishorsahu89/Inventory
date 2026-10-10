using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.GetWhatsAppTemplates;

public record GetWhatsAppTemplatesQuery : IRequest<IReadOnlyList<WhatsAppTemplateDto>>;
