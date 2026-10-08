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

    public async Task SendAsync(InboxChannelSetting setting, string recipientIgId, string body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(setting.AccessToken))
        {
            _log.LogWarning("Instagram not configured — message not delivered to {IgId}", recipientIgId);
            return;
        }

        // Instagram Messaging API sends via the page's access token
        var url = $"https://graph.facebook.com/v19.0/me/messages?access_token={setting.AccessToken}";

        var payload = new
        {
            recipient = new { id = recipientIgId },
            message = new { text = body }
        };

        var response = await _http.PostAsJsonAsync(url, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _log.LogError("Instagram send failed ({Status}): {Error}", response.StatusCode, err);
        }
    }
}
