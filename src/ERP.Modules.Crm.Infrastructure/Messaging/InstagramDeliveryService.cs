using System.Net.Http.Json;
using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Messaging;

public class InstagramDeliveryService
{
    private readonly HttpClient _http;
    private readonly ILogger<InstagramDeliveryService> _log;

    public InstagramDeliveryService(HttpClient http, ILogger<InstagramDeliveryService> log)
    {
        _http = http;
        _log = log;
    }

    public async Task<(string? MessageId, string? Error)> SendAsync(InboxChannelSetting setting, string recipientIgId, string body, CancellationToken ct,
        string? attachmentUrl = null)
    {
        if (string.IsNullOrWhiteSpace(setting.AccessToken) || string.IsNullOrWhiteSpace(setting.PageId))
        {
            _log.LogWarning("Instagram not configured — message not delivered to {IgId}", recipientIgId);
            return (null, "Instagram channel is not fully configured (missing AccessToken or PageId).");
        }

        // Instagram PSIDs are numeric strings. Non-numeric IDs come from comments/story-mentions
        // which cannot receive DMs — surface a clear error rather than a cryptic Meta 400.
        if (!System.Text.RegularExpressions.Regex.IsMatch(recipientIgId, @"^\d+$"))
        {
            _log.LogWarning("Instagram DM skipped — ExternalId '{IgId}' is not a valid PSID (may be a comment/mention)", recipientIgId);
            return (null, $"Cannot send Instagram DM: the conversation ID '{recipientIgId}' is not a valid Instagram user ID. Instagram DMs can only be sent to users who have messaged you first.");
        }

        var url = $"https://graph.facebook.com/v22.0/{setting.PageId}/messages?access_token={setting.AccessToken}";

        object payload = !string.IsNullOrWhiteSpace(attachmentUrl)
            ? new
            {
                recipient = new { id = recipientIgId },
                message = new
                {
                    attachment = new { type = "image", payload = new { url = attachmentUrl, is_reusable = true } }
                }
            }
            : new
            {
                recipient = new { id = recipientIgId },
                message = new { text = body }
            };

        var response = await _http.PostAsJsonAsync(url, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _log.LogError("Instagram send failed ({Status}): {Error}", response.StatusCode, err);
            return (null, $"Instagram API error {(int)response.StatusCode}: {err}");
        }
        return (null, null);
    }
}
