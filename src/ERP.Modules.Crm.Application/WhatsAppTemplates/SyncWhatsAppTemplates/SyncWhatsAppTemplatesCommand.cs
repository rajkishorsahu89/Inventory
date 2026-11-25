using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.SyncWhatsAppTemplates;

public record SyncWhatsAppTemplatesCommand(string Channel = "WhatsApp") : IRequest<SyncWhatsAppTemplatesResult>;

public record SyncWhatsAppTemplatesResult(int Added, int Updated, int Total);
