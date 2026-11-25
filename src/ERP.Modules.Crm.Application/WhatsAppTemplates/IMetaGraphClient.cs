using ERP.Modules.Crm.Application.SocialPages;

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
    // ── WhatsApp templates ─────────────────────────────────────────────────
    Task<IReadOnlyList<MetaTemplateDto>> GetApprovedTemplatesAsync(string wabaId, string accessToken, CancellationToken ct);

    // ── Facebook Page posts ────────────────────────────────────────────────
    Task<IReadOnlyList<SocialPostDto>> GetFacebookPagePostsAsync(string pageId, string accessToken, CancellationToken ct);
    Task<string> CreateFacebookPagePostAsync(string pageId, string accessToken, string message, string? imageUrl, DateTime? scheduledAt, CancellationToken ct);
    Task DeleteFacebookPagePostAsync(string postId, string accessToken, CancellationToken ct);

    // ── Instagram posts ────────────────────────────────────────────────────
    Task<IReadOnlyList<SocialPostDto>> GetInstagramMediaAsync(string igAccountId, string accessToken, CancellationToken ct);
    Task<string> CreateInstagramPostAsync(string igAccountId, string accessToken, string caption, string imageUrl, CancellationToken ct);
    Task DeleteInstagramPostAsync(string mediaId, string accessToken, CancellationToken ct);

    // ── Account discovery ──────────────────────────────────────────────────
    Task<string?> GetInstagramAccountIdAsync(string pageId, string accessToken, CancellationToken ct);
}
