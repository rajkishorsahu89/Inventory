using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using ERP.BuildingBlocks.Domain;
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

                // Log full detail server-side; show a clean message to the user.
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

        return quickReplies.Length > 0
            ? JsonSerializer.Serialize(quickReplies)
            : null;
    }

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private record MetaTemplatesPage(
        [property: JsonPropertyName("data")] List<MetaTemplateRaw>? Data,
        [property: JsonPropertyName("paging")] MetaPaging? Paging);

    private record MetaPaging(
        [property: JsonPropertyName("next")] string? Next);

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
}
