using System.Net.Http.Json;
using ERP.Modules.Crm.Domain.InboxSettings;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Messaging;

public class WhatsAppDeliveryService
{
    private readonly HttpClient _http;
    private readonly ILogger<WhatsAppDeliveryService> _log;

    public WhatsAppDeliveryService(HttpClient http, ILogger<WhatsAppDeliveryService> log)
    {
        _http = http;
        _log = log;
    }

    public async Task SendAsync(InboxChannelSetting setting, string recipientPhone, string body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(setting.PhoneNumberId) || string.IsNullOrWhiteSpace(setting.AccessToken))
        {
            _log.LogWarning("WhatsApp not configured — message not delivered to {Phone}", recipientPhone);
            return;
        }

        var url = $"https://graph.facebook.com/v19.0/{setting.PhoneNumberId}/messages";
        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", setting.AccessToken);

        var payload = new
        {
            messaging_product = "whatsapp",
            to = recipientPhone,
            type = "text",
            text = new { body }
        };

        var response = await _http.PostAsJsonAsync(url, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _log.LogError("WhatsApp send failed ({Status}): {Error}", response.StatusCode, err);
        }
    }
}
