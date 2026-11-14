using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/attachments")]
[Authorize]
[RequireModule("CRM")]
public class AttachmentsController : ControllerBase
{
    private static readonly HashSet<string> AllowedMime = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/gif", "image/webp",
        "video/mp4", "video/quicktime",
        "audio/mpeg", "audio/ogg", "audio/wav",
        "application/pdf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    private readonly IWebHostEnvironment _env;

    public AttachmentsController(IWebHostEnvironment env) => _env = env;

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    [RequestSizeLimit(25 * 1024 * 1024)] // 25 MB
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");

        if (!AllowedMime.Contains(file.ContentType))
            return BadRequest($"File type '{file.ContentType}' is not allowed.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{ext}";
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadsDir);

        var filePath = Path.Combine(uploadsDir, fileName);
        await using var stream = System.IO.File.Create(filePath);
        await file.CopyToAsync(stream, cancellationToken);

        var attachmentType = file.ContentType switch
        {
            var t when t.StartsWith("image/") => "image",
            var t when t.StartsWith("video/") => "video",
            var t when t.StartsWith("audio/") => "audio",
            _                                  => "document",
        };

        var url = $"/uploads/{fileName}";
        return Ok(new { url, attachmentType, fileName = file.FileName, size = file.Length });
    }
}
