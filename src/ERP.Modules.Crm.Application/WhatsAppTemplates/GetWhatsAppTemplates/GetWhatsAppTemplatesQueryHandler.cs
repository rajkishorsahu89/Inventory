using ERP.Modules.Crm.Domain.InboxSettings;
using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.GetWhatsAppTemplates;

public class GetWhatsAppTemplatesQueryHandler : IRequestHandler<GetWhatsAppTemplatesQuery, IReadOnlyList<WhatsAppTemplateDto>>
{
    private readonly IWhatsAppTemplateRepository _repo;

    public GetWhatsAppTemplatesQueryHandler(IWhatsAppTemplateRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<WhatsAppTemplateDto>> Handle(GetWhatsAppTemplatesQuery request, CancellationToken cancellationToken)
    {
        var templates = await _repo.GetAllAsync(cancellationToken);
        return templates.Select(t => new WhatsAppTemplateDto(t.Id, t.Name, t.Language, t.Category, t.BodyText, t.IsActive)).ToList();
    }
}
