using ERP.Modules.Crm.Domain.InboxSettings;
using MediatR;

namespace ERP.Modules.Crm.Application.WhatsAppTemplates.GetWhatsAppTemplates;

public class GetWhatsAppTemplatesQueryHandler : IRequestHandler<GetWhatsAppTemplatesQuery, IReadOnlyList<WhatsAppTemplateDto>>
{
    private readonly IWhatsAppTemplateRepository _repo;

    public GetWhatsAppTemplatesQueryHandler(IWhatsAppTemplateRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<WhatsAppTemplateDto>> Handle(GetWhatsAppTemplatesQuery request, CancellationToken cancellationToken)
    {
        var templates = string.IsNullOrWhiteSpace(request.Channel)
            ? await _repo.GetAllAsync(cancellationToken)
            : await _repo.GetByChannelAsync(request.Channel, cancellationToken);

        return templates.Select(t => new WhatsAppTemplateDto(
            t.Id, t.Channel, t.Name, t.Language, t.Category, t.BodyText, t.IsActive,
            t.MetaTemplateId,
            ParseButtons(t.ButtonsJson),
            t.LastSyncedAt)).ToList();
    }

    private static string[]? ParseButtons(string? json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try { return System.Text.Json.JsonSerializer.Deserialize<string[]>(json); }
        catch { return null; }
    }
}
