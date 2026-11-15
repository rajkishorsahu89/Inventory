namespace ERP.Modules.Crm.Application.WhatsAppTemplates;

public record MetaTemplateDto(
    string Id,
    string Name,
    string Status,
    string Category,
    string Language,
    string BodyText,
    string? ButtonsJson);

public interface IMetaGraphClient
{
    Task<IReadOnlyList<MetaTemplateDto>> GetApprovedTemplatesAsync(string wabaId, string accessToken, CancellationToken ct);
}
