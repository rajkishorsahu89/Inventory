using System.Text.Json;
using System.Text.Json.Serialization;
using ERP.Modules.Crm.Application.Conversations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Crm.Infrastructure.Messaging;

public class WhatsAppMediaService : IWhatsAppMediaService
{
    private readonly HttpClient _http;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<WhatsAppMediaService> _log;

    public WhatsAppMediaService(HttpClient http, IWebHostEnvironment env, ILogger<WhatsAppMediaService> log)
    {
        _http = http;
        _env = env;
        _log = log;
    }

    public async Task<(string LocalUrl, string AttachmentType)?> DownloadAndSaveAsync(
        string mediaId, string accessToken, CancellationToken ct)
    {
        try
        {
            // 1. Resolve media URL
            var req = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://graph.facebook.com/v19.0/{mediaId}");
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            var infoResponse = await _http.SendAsync(req, ct);
            if (!infoResponse.IsSuccessStatusCode) return null;

            var info = await JsonSerializer.DeserializeAsync<WhatsAppMediaInfo>(
                await infoResponse.Content.ReadAsStreamAsync(ct),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, ct);

            if (info?.Url is null) return null;

            // 2. Download media
            var dlReq = new HttpRequestMessage(HttpMethod.Get, info.Url);
            dlReq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

            var dlResponse = await _http.SendAsync(dlReq, ct);
            if (!dlResponse.IsSuccessStatusCode) return null;

            var bytes = await dlResponse.Content.ReadAsByteArrayAsync(ct);

            // 3. Save to wwwroot/uploads
            var ext = MimeTypeToExtension(info.MimeType ?? "application/octet-stream");
            var filename = $"{Guid.NewGuid()}{ext}";
            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsDir);
            await File.WriteAllBytesAsync(Path.Combine(uploadsDir, filename), bytes, ct);

            var attachmentType = MimeTypeToAttachmentType(info.MimeType ?? "");
            return ($"/uploads/{filename}", attachmentType);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to download WhatsApp media {MediaId}", mediaId);
            return null;
        }
    }

    private static string MimeTypeToExtension(string mimeType) => mimeType switch
    {
        "image/jpeg" => ".jpg",
        "image/png"  => ".png",
        "image/webp" => ".webp",
        "video/mp4"  => ".mp4",
        "audio/ogg"  => ".ogg",
        "audio/mpeg" => ".mp3",
        "application/pdf" => ".pdf",
        _ => ".bin"
    };

    private static string MimeTypeToAttachmentType(string mimeType)
    {
        if (mimeType.StartsWith("image/")) return "image";
        if (mimeType.StartsWith("video/")) return "video";
        if (mimeType.StartsWith("audio/")) return "audio";
        return "file";
    }

    private class WhatsAppMediaInfo
    {
        public string? Url { get; set; }
        [JsonPropertyName("mime_type")] public string? MimeType { get; set; }
        [JsonPropertyName("file_size")] public long? FileSize { get; set; }
        public string? Id { get; set; }
    }
}
