using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ERP.BuildingBlocks.Domain;
using ERP.Modules.Crm.Application.SocialPages;
using ERP.Modules.Crm.Application.WhatsAppTemplates;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Messaging;

public class MetaGraphClient : IMetaGraphClient
{
    private readonly HttpClient _http;
    private readonly ILogger<MetaGraphClient> _log;
    private const string BaseUrl = "https://graph.facebook.com/v19.0";

    public MetaGraphClient(HttpClient http, ILogger<MetaGraphClient> log)
    {
        _http = http;
        _log = log;
    }

    // ── WhatsApp templates ─────────────────────────────────────────────────

    public async Task<IReadOnlyList<MetaTemplateDto>> GetApprovedTemplatesAsync(string wabaId, string accessToken, CancellationToken ct)
    {
        var url = $"{BaseUrl}/{wabaId}/message_templates" +
                  "?fields=id,name,status,category,language,components" +
                  "&limit=200" +
                  $"&access_token={Uri.EscapeDataString(accessToken)}";

        var results = new List<MetaTemplateDto>();
        string? nextUrl = url;

        while (nextUrl is not null)
        {
            var response = await _http.GetAsync(nextUrl, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _log.LogWarning("Meta templates API error {Status}: {Body}", response.StatusCode, body);

                if (body.Contains("message_templates") && body.Contains("nonexisting field"))
                    throw new DomainException("Template sync is not available for this WhatsApp Business Account. This usually means you are using a Meta test/sandbox number. Template sync requires a real WhatsApp Business Account with approved templates.");

                if (body.Contains("Session has expired") || body.Contains("error_subcode\":463") || body.Contains("OAuthException") || body.Contains("Invalid OAuth"))
                    throw new DomainException("The WhatsApp access token has expired or is invalid. Please generate a new token in Meta App Dashboard → WhatsApp → API Setup and update it in Inbox Settings.");

                if (body.Contains("Invalid WABA") || body.Contains("does not exist") || body.Contains("(#100)"))
                    throw new DomainException("The WABA ID is invalid or your access token does not have access to it. Check the WABA ID in Inbox Settings.");

                _log.LogError("Unexpected Meta API error {Status}: {Body}", response.StatusCode, body);
                throw new DomainException($"Meta API returned an error ({(int)response.StatusCode}). Check the server logs for details.");
            }

            var page = JsonSerializer.Deserialize<MetaTemplatesPage>(body, _jsonOptions);
            if (page?.Data is null) break;

            foreach (var t in page.Data)
            {
                if (!string.Equals(t.Status, "APPROVED", StringComparison.OrdinalIgnoreCase)) continue;

                var bodyText = ExtractBodyText(t.Components);
                var buttonsJson = ExtractButtonsJson(t.Components);

                results.Add(new MetaTemplateDto(
                    t.Id ?? "",
                    t.Name ?? "",
                    t.Status ?? "",
                    t.Category ?? "",
                    t.Language ?? "",
                    bodyText,
                    buttonsJson));
            }

            nextUrl = page.Paging?.Next;
        }

        return results;
    }

    // ── Facebook Page posts ────────────────────────────────────────────────

    public async Task<IReadOnlyList<SocialPostDto>> GetFacebookPagePostsAsync(string pageId, string accessToken, CancellationToken ct)
    {
        var url = $"{BaseUrl}/{pageId}/posts" +
                  "?fields=id,message,full_picture,permalink_url,created_time,scheduled_publish_time," +
                  "likes.summary(true),comments.summary(true),shares" +
                  "&limit=20" +
                  $"&access_token={Uri.EscapeDataString(accessToken)}";

        var response = await _http.GetAsync(url, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _log.LogWarning("Meta page posts API error {Status}: {Body}", response.StatusCode, body);
            ThrowTokenError(body);
            throw new DomainException($"Could not load Facebook posts ({(int)response.StatusCode}).");
        }

        var page = JsonSerializer.Deserialize<FbPostsPage>(body, _jsonOptions);
        return page?.Data?.Select(p => new SocialPostDto(
            p.Id ?? "",
            p.Message ?? "",
            p.FullPicture,
            p.PermalinkUrl,
            ParseFbDate(p.CreatedTime),
            p.Likes?.Summary?.TotalCount ?? 0,
            p.Comments?.Summary?.TotalCount ?? 0,
            p.Shares?.Count ?? 0,
            0,
            p.ScheduledPublishTime is not null,
            p.ScheduledPublishTime is not null ? DateTimeOffset.FromUnixTimeSeconds(p.ScheduledPublishTime.Value).UtcDateTime : null
        )).ToList() ?? [];
    }

    public async Task<string> CreateFacebookPagePostAsync(string pageId, string accessToken, string message, string? imageUrl, DateTime? scheduledAt, CancellationToken ct)
    {
        var endpoint = imageUrl is not null
            ? $"{BaseUrl}/{pageId}/photos"
            : $"{BaseUrl}/{pageId}/feed";

        var payload = new Dictionary<string, string>
        {
            ["access_token"] = accessToken,
            ["message"] = message,
        };

        if (imageUrl is not null)
            payload["url"] = imageUrl;

        if (scheduledAt.HasValue)
        {
            payload["published"] = "false";
            payload["scheduled_publish_time"] = new DateTimeOffset(scheduledAt.Value).ToUnixTimeSeconds().ToString();
        }

        var content = new FormUrlEncodedContent(payload);
        var response = await _http.PostAsync(endpoint, content, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _log.LogWarning("Meta create post error {Status}: {Body}", response.StatusCode, body);
            ThrowTokenError(body);
            throw new DomainException($"Could not publish post ({(int)response.StatusCode}).");
        }

        var result = JsonSerializer.Deserialize<FbCreateResult>(body, _jsonOptions);
        return result?.Id ?? result?.PostId ?? "";
    }

    public async Task DeleteFacebookPagePostAsync(string postId, string accessToken, CancellationToken ct)
    {
        var url = $"{BaseUrl}/{postId}?access_token={Uri.EscapeDataString(accessToken)}";
        var response = await _http.DeleteAsync(url, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            _log.LogWarning("Meta delete post error {Status}: {Body}", response.StatusCode, body);
            throw new DomainException($"Could not delete post ({(int)response.StatusCode}).");
        }
    }

    // ── Instagram posts ────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SocialPostDto>> GetInstagramMediaAsync(string igAccountId, string accessToken, CancellationToken ct)
    {
        var url = $"{BaseUrl}/{igAccountId}/media" +
                  "?fields=id,caption,media_url,permalink,timestamp,like_count,comments_count" +
                  "&limit=20" +
                  $"&access_token={Uri.EscapeDataString(accessToken)}";

        var response = await _http.GetAsync(url, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            _log.LogWarning("Meta IG media API error {Status}: {Body}", response.StatusCode, body);
            ThrowTokenError(body);
            throw new DomainException($"Could not load Instagram posts ({(int)response.StatusCode}).");
        }

        var page = JsonSerializer.Deserialize<IgMediaPage>(body, _jsonOptions);
        return page?.Data?.Select(m => new SocialPostDto(
            m.Id ?? "",
            m.Caption ?? "",
            m.MediaUrl,
            m.Permalink,
            DateTime.TryParse(m.Timestamp, out var dt) ? dt : DateTime.UtcNow,
            m.LikeCount ?? 0,
            m.CommentsCount ?? 0,
            0,
            0,
            false,
            null
        )).ToList() ?? [];
    }

    public async Task<string> CreateInstagramPostAsync(string igAccountId, string accessToken, string caption, string imageUrl, CancellationToken ct)
    {
        // Step 1: create container
        var containerUrl = $"{BaseUrl}/{igAccountId}/media";
        var containerPayload = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["access_token"] = accessToken,
            ["caption"] = caption,
            ["image_url"] = imageUrl,
        });

        var containerResp = await _http.PostAsync(containerUrl, containerPayload, ct);
        var containerBody = await containerResp.Content.ReadAsStringAsync(ct);

        if (!containerResp.IsSuccessStatusCode)
        {
            _log.LogWarning("IG container error {Status}: {Body}", containerResp.StatusCode, containerBody);
            ThrowTokenError(containerBody);
            throw new DomainException($"Could not create Instagram post container ({(int)containerResp.StatusCode}).");
        }

        var containerId = JsonSerializer.Deserialize<FbCreateResult>(containerBody, _jsonOptions)?.Id
            ?? throw new DomainException("Instagram did not return a container ID.");

        // Step 2: publish
        var publishUrl = $"{BaseUrl}/{igAccountId}/media_publish";
        var publishPayload = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["access_token"] = accessToken,
            ["creation_id"] = containerId,
        });

        var publishResp = await _http.PostAsync(publishUrl, publishPayload, ct);
        var publishBody = await publishResp.Content.ReadAsStringAsync(ct);

        if (!publishResp.IsSuccessStatusCode)
        {
            _log.LogWarning("IG publish error {Status}: {Body}", publishResp.StatusCode, publishBody);
            throw new DomainException($"Could not publish Instagram post ({(int)publishResp.StatusCode}).");
        }

        return JsonSerializer.Deserialize<FbCreateResult>(publishBody, _jsonOptions)?.Id ?? containerId;
    }

    public async Task DeleteInstagramPostAsync(string mediaId, string accessToken, CancellationToken ct)
    {
        var url = $"{BaseUrl}/{mediaId}?access_token={Uri.EscapeDataString(accessToken)}";
        var response = await _http.DeleteAsync(url, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            _log.LogWarning("IG delete media error {Status}: {Body}", response.StatusCode, body);
            throw new DomainException($"Could not delete Instagram post ({(int)response.StatusCode}).");
        }
    }

    // ── Account discovery ──────────────────────────────────────────────────

    public async Task<string?> GetInstagramAccountIdAsync(string pageId, string accessToken, CancellationToken ct)
    {
        var url = $"{BaseUrl}/{pageId}?fields=instagram_business_account&access_token={Uri.EscapeDataString(accessToken)}";
        var response = await _http.GetAsync(url, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode) return null;

        var result = JsonSerializer.Deserialize<FbPageIgAccount>(body, _jsonOptions);
        return result?.InstagramBusinessAccount?.Id;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private static void ThrowTokenError(string body)
    {
        if (body.Contains("Session has expired") || body.Contains("OAuthException") || body.Contains("Invalid OAuth") || body.Contains("error_subcode\":463"))
            throw new DomainException("The Facebook access token has expired or is invalid. Please reconnect your page in Marketing → Social Pages.");
    }

    private static DateTime ParseFbDate(string? s) =>
        DateTime.TryParse(s, out var dt) ? dt : DateTime.UtcNow;

    private static string ExtractBodyText(List<MetaComponent>? components)
    {
        if (components is null) return "";
        var body = components.FirstOrDefault(c => string.Equals(c.Type, "BODY", StringComparison.OrdinalIgnoreCase));
        return body?.Text ?? "";
    }

    private static string? ExtractButtonsJson(List<MetaComponent>? components)
    {
        if (components is null) return null;
        var btns = components.FirstOrDefault(c => string.Equals(c.Type, "BUTTONS", StringComparison.OrdinalIgnoreCase));
        if (btns?.Buttons is null || btns.Buttons.Count == 0) return null;

        var quickReplies = btns.Buttons
            .Where(b => string.Equals(b.Type, "QUICK_REPLY", StringComparison.OrdinalIgnoreCase))
            .Select(b => b.Text ?? "")
            .Where(t => !string.IsNullOrEmpty(t))
            .ToArray();

        return quickReplies.Length > 0 ? JsonSerializer.Serialize(quickReplies) : null;
    }

    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    // ── Response models ────────────────────────────────────────────────────

    private record MetaTemplatesPage(
        [property: JsonPropertyName("data")] List<MetaTemplateRaw>? Data,
        [property: JsonPropertyName("paging")] MetaPaging? Paging);

    private record MetaPaging([property: JsonPropertyName("next")] string? Next);

    private record MetaTemplateRaw(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("category")] string? Category,
        [property: JsonPropertyName("language")] string? Language,
        [property: JsonPropertyName("components")] List<MetaComponent>? Components);

    private record MetaComponent(
        [property: JsonPropertyName("type")] string? Type,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("buttons")] List<MetaButton>? Buttons);

    private record MetaButton(
        [property: JsonPropertyName("type")] string? Type,
        [property: JsonPropertyName("text")] string? Text);

    private record FbPostsPage([property: JsonPropertyName("data")] List<FbPostRaw>? Data);

    private record FbPostRaw(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("message")] string? Message,
        [property: JsonPropertyName("full_picture")] string? FullPicture,
        [property: JsonPropertyName("permalink_url")] string? PermalinkUrl,
        [property: JsonPropertyName("created_time")] string? CreatedTime,
        [property: JsonPropertyName("scheduled_publish_time")] long? ScheduledPublishTime,
        [property: JsonPropertyName("likes")] FbSummaryContainer? Likes,
        [property: JsonPropertyName("comments")] FbSummaryContainer? Comments,
        [property: JsonPropertyName("shares")] FbShareCount? Shares);

    private record FbSummaryContainer([property: JsonPropertyName("summary")] FbSummary? Summary);
    private record FbSummary([property: JsonPropertyName("total_count")] int TotalCount);
    private record FbShareCount([property: JsonPropertyName("count")] int Count);

    private record FbCreateResult(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("post_id")] string? PostId);

    private record FbPageIgAccount(
        [property: JsonPropertyName("instagram_business_account")] IgAccountRef? InstagramBusinessAccount);

    private record IgAccountRef([property: JsonPropertyName("id")] string? Id);

    private record IgMediaPage([property: JsonPropertyName("data")] List<IgMediaRaw>? Data);

    private record IgMediaRaw(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("caption")] string? Caption,
        [property: JsonPropertyName("media_url")] string? MediaUrl,
        [property: JsonPropertyName("permalink")] string? Permalink,
        [property: JsonPropertyName("timestamp")] string? Timestamp,
        [property: JsonPropertyName("like_count")] int? LikeCount,
        [property: JsonPropertyName("comments_count")] int? CommentsCount);
}
