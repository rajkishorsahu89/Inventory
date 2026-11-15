using System.Net.Http.Json;
using System.Text.Json;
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

    public async Task<(string? MessageId, string? Error)> SendAsync(InboxChannelSetting setting, string recipientPhone, string body, CancellationToken ct,
        string? attachmentUrl = null, string? attachmentType = null,
        string? templateName = null, string? templateLanguage = null)
    {
        if (string.IsNullOrWhiteSpace(setting.PhoneNumberId) || string.IsNullOrWhiteSpace(setting.AccessToken))
        {
            _log.LogWarning("WhatsApp not configured — message not delivered to {Phone}", recipientPhone);
            return (null, "WhatsApp channel is not fully configured (missing PhoneNumberId or AccessToken).");
        }

        // Strip leading + — WhatsApp Cloud API expects digits only (e.g. 917795851805 not +917795851805)
        recipientPhone = recipientPhone.TrimStart('+');

        var apiUrl = $"https://graph.facebook.com/v22.0/{setting.PhoneNumberId}/messages";
        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", setting.AccessToken);

        object payload;

        if (!string.IsNullOrWhiteSpace(templateName))
        {
            payload = new
            {
                messaging_product = "whatsapp",
                to = recipientPhone,
                type = "template",
                template = new
                {
                    name = templateName,
                    language = new { code = templateLanguage ?? "en_US" },
                    components = Array.Empty<object>()
                }
            };
        }
        else if (!string.IsNullOrWhiteSpace(attachmentUrl))
        {
            var mediaType = attachmentType switch
            {
                "image" => "image",
                "video" => "video",
                "audio" => "audio",
                _       => "document",
            };
            payload = mediaType switch
            {
                "image"    => new { messaging_product = "whatsapp", to = recipientPhone, type = "image",    image    = new { link = attachmentUrl, caption = body } },
                "video"    => new { messaging_product = "whatsapp", to = recipientPhone, type = "video",    video    = new { link = attachmentUrl, caption = body } },
                "audio"    => new { messaging_product = "whatsapp", to = recipientPhone, type = "audio",    audio    = new { link = attachmentUrl } },
                _          => new { messaging_product = "whatsapp", to = recipientPhone, type = "document", document = new { link = attachmentUrl, caption = body } },
            };
        }
        else
        {
            payload = new { messaging_product = "whatsapp", to = recipientPhone, type = "text", text = new { body } };
        }

        var response = await _http.PostAsJsonAsync(apiUrl, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _log.LogError("WhatsApp send failed ({Status}): {Error}", response.StatusCode, err);
            // Extract the Meta error message if available
            try
            {
                using var errDoc = JsonDocument.Parse(err);
                var metaMsg = errDoc.RootElement
                    .GetProperty("error")
                    .GetProperty("message")
                    .GetString();
                return (null, metaMsg ?? err);
            }
            catch
            {
                return (null, $"WhatsApp API error {(int)response.StatusCode}: {err}");
            }
        }

        try
        {
            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var msgId = doc.RootElement
                .GetProperty("messages")[0]
                .GetProperty("id")
                .GetString();
            return (msgId, null);
        }
        catch
        {
            return (null, null);
        }
    }

    public async Task<(string? MessageId, string? Error)> SendInteractiveListAsync(
        InboxChannelSetting setting, string recipientPhone, string bodyText,
        string listButtonText, string listSectionsJson, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(setting.PhoneNumberId) || string.IsNullOrWhiteSpace(setting.AccessToken))
            return (null, "WhatsApp channel is not fully configured.");

        recipientPhone = recipientPhone.TrimStart('+');
        var apiUrl = $"https://graph.facebook.com/v22.0/{setting.PhoneNumberId}/messages";
        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", setting.AccessToken);

        List<object> sections;
        try
        {
            sections = System.Text.Json.JsonSerializer.Deserialize<List<object>>(listSectionsJson) ?? [];
        }
        catch
        {
            return (null, "Invalid listSectionsJson — could not parse.");
        }

        var payload = new
        {
            messaging_product = "whatsapp",
            to = recipientPhone,
            type = "interactive",
            interactive = new
            {
                type = "list",
                body = new { text = bodyText },
                action = new
                {
                    button = listButtonText,
                    sections
                }
            }
        };

        var response = await _http.PostAsJsonAsync(apiUrl, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            _log.LogError("WhatsApp interactive list send failed ({Status}): {Error}", response.StatusCode, err);
            try
            {
                using var errDoc = JsonDocument.Parse(err);
                var metaMsg = errDoc.RootElement.GetProperty("error").GetProperty("message").GetString();
                return (null, metaMsg ?? err);
            }
            catch { return (null, $"WhatsApp API error {(int)response.StatusCode}: {err}"); }
        }

        try
        {
            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var msgId = doc.RootElement.GetProperty("messages")[0].GetProperty("id").GetString();
            return (msgId, null);
        }
        catch { return (null, null); }
    }
}
