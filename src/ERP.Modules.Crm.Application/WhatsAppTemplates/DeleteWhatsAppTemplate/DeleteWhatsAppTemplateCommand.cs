using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.DeleteWhatsAppTemplate;

public record DeleteWhatsAppTemplateCommand(Guid Id) : IRequest;
