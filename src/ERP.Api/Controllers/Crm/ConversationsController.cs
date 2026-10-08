using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Application.Conversations.AssignConversation;
using ERP.Modules.Crm.Application.Conversations.CloseConversation;
using ERP.Modules.Crm.Application.Conversations.GetConversation;
using ERP.Modules.Crm.Application.Conversations.GetConversations;
using ERP.Modules.Crm.Application.Conversations.RecordInboundMessage;
using ERP.Modules.Crm.Application.Conversations.SendMessage;
using ERP.Modules.Crm.Application.InboxSettings;
using ERP.Modules.Crm.Application.InboxSettings.GetInboxSettings;
using ERP.Modules.Crm.Application.InboxSettings.SaveInboxSetting;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/conversations")]
[Authorize]
[RequireModule("CRM")]
public class ConversationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ConversationsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetConversationsQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<ConversationDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetConversationQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id:guid}/messages")]
    [RequirePermission("Lead.Edit")]
    public async Task<ActionResult<MessageDto>> SendMessage(Guid id, [FromBody] SendMessageRequest req, CancellationToken cancellationToken)
    {
        var msg = await _mediator.Send(new SendMessageCommand(id, req.Body, "Agent"), cancellationToken);
        return Ok(msg);
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("Lead.Edit")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CloseConversationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/assign")]
    [RequirePermission("Lead.Edit")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest req, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AssignConversationCommand(id, req.AgentId, req.AgentName), cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/crm/inbox-settings")]
[Authorize]
[RequireModule("CRM")]
public class InboxSettingsController : ControllerBase
{
    private readonly IMediator _mediator;

    public InboxSettingsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<InboxSettingDto>>> GetAll(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetInboxSettingsQuery(), cancellationToken));

    [HttpPut("{channel}")]
    [RequirePermission("Lead.Edit")]
    public async Task<IActionResult> Save(string channel, [FromBody] SaveInboxSettingRequest req, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SaveInboxSettingCommand(
            channel,
            req.IsEnabled,
            req.AccessToken,
            req.AppSecret,
            req.WebhookVerifyToken,
            req.PhoneNumberId,
            req.PageId,
            req.SmtpHost,
            req.SmtpPort,
            req.SmtpUseSsl,
            req.SmtpUser,
            req.SmtpPassword,
            req.FromAddress,
            req.FromName
        ), cancellationToken);
        return NoContent();
    }
}

// ─── Webhook Controller ────────────────────────────────────────────────────

[ApiController]
[Route("api/webhooks")]
public class InboxWebhooksController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ERP.Modules.Crm.Domain.InboxSettings.IInboxChannelSettingRepository _settings;

    public InboxWebhooksController(
        IMediator mediator,
        ERP.Modules.Crm.Domain.InboxSettings.IInboxChannelSettingRepository settings)
    {
        _mediator = mediator;
        _settings = settings;
    }

    // ── WhatsApp ────────────────────────────────────────────────────────────

    [HttpGet("whatsapp")]
    public async Task<IActionResult> WhatsAppVerify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.challenge")] string? challenge,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        CancellationToken ct)
    {
        var setting = await _settings.GetByChannelAsync(Channel.WhatsApp, ct);
        if (setting is null || setting.WebhookVerifyToken != verifyToken || mode != "subscribe")
            return Forbid();
        return Content(challenge ?? "", "text/plain");
    }

    [HttpPost("whatsapp")]
    public async Task<IActionResult> WhatsAppInbound(CancellationToken ct)
    {
        if (!await VerifyMetaSignature(Channel.WhatsApp, ct))
            return Forbid();

        using var reader = new StreamReader(Request.Body);
        var json = await reader.ReadToEndAsync(ct);
        var root = JsonSerializer.Deserialize<WhatsAppWebhookRoot>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        foreach (var entry in root?.Entry ?? [])
        foreach (var change in entry.Changes ?? [])
        {
            var val = change.Value;
            if (val?.Messages is null) continue;

            foreach (var msg in val.Messages)
            {
                if (msg.Type != "text") continue;
                var name = val.Contacts?.FirstOrDefault(c => c.WaId == msg.From)?.Profile?.Name ?? msg.From;
                await _mediator.Send(
                    new RecordInboundMessageCommand(Channel.WhatsApp, msg.From, name, msg.Text?.Body ?? ""),
                    ct);
            }
        }

        return Ok();
    }

    // ── Instagram ───────────────────────────────────────────────────────────

    [HttpGet("instagram")]
    public async Task<IActionResult> InstagramVerify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.challenge")] string? challenge,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        CancellationToken ct)
    {
        var setting = await _settings.GetByChannelAsync(Channel.Instagram, ct);
        if (setting is null || setting.WebhookVerifyToken != verifyToken || mode != "subscribe")
            return Forbid();
        return Content(challenge ?? "", "text/plain");
    }

    [HttpPost("instagram")]
    public async Task<IActionResult> InstagramInbound(CancellationToken ct)
    {
        if (!await VerifyMetaSignature(Channel.Instagram, ct))
            return Forbid();

        using var reader = new StreamReader(Request.Body);
        var json = await reader.ReadToEndAsync(ct);
        var root = JsonSerializer.Deserialize<InstagramWebhookRoot>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        foreach (var entry in root?.Entry ?? [])
        foreach (var ev in entry.Messaging ?? [])
        {
            if (ev.Message?.Text is null) continue;
            var senderId = ev.Sender?.Id ?? "unknown";
            await _mediator.Send(
                new RecordInboundMessageCommand(Channel.Instagram, senderId, senderId, ev.Message.Text),
                ct);
        }

        return Ok();
    }

    // ── Email (Sendgrid / Mailgun inbound parse) ────────────────────────────

    [HttpPost("email")]
    public async Task<IActionResult> EmailInbound([FromForm] EmailInboundForm form, CancellationToken ct)
    {
        var from = form.From ?? "unknown";
        var text = form.Text ?? form.Html ?? "(empty)";
        await _mediator.Send(
            new RecordInboundMessageCommand(Channel.Email, from, from, text),
            ct);
        return Ok();
    }

    // ── Signature verification ──────────────────────────────────────────────

    private async Task<bool> VerifyMetaSignature(Channel channel, CancellationToken ct)
    {
        if (!Request.Headers.TryGetValue("X-Hub-Signature-256", out var sigHeader))
            return false;

        var setting = await _settings.GetByChannelAsync(channel, ct);
        if (setting?.AppSecret is null) return false;

        Request.EnableBuffering();
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, ct);
        Request.Body.Position = 0;

        var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(setting.AppSecret));
        var hash = hmac.ComputeHash(ms.ToArray());
        var expected = "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
        return sigHeader.ToString() == expected;
    }
}

// ─── Request / response models ─────────────────────────────────────────────

public record SendMessageRequest(string Body);
public record AssignRequest(Guid? AgentId, string? AgentName);

public record SaveInboxSettingRequest(
    bool IsEnabled,
    string? AccessToken,
    string? AppSecret,
    string? WebhookVerifyToken,
    string? PhoneNumberId,
    string? PageId,
    string? SmtpHost,
    int? SmtpPort,
    bool SmtpUseSsl,
    string? SmtpUser,
    string? SmtpPassword,
    string? FromAddress,
    string? FromName
);

public record EmailInboundForm(
    [property: Microsoft.AspNetCore.Mvc.FromForm(Name = "from")] string? From,
    [property: Microsoft.AspNetCore.Mvc.FromForm(Name = "text")] string? Text,
    [property: Microsoft.AspNetCore.Mvc.FromForm(Name = "html")] string? Html
);

// ─── Meta webhook payload models ───────────────────────────────────────────

public class WhatsAppWebhookRoot
{
    public List<WhatsAppEntry>? Entry { get; set; }
}

public class WhatsAppEntry
{
    public List<WhatsAppChange>? Changes { get; set; }
}

public class WhatsAppChange
{
    public WhatsAppValue? Value { get; set; }
}

public class WhatsAppValue
{
    public List<WhatsAppMessage>? Messages { get; set; }
    public List<WhatsAppContact>? Contacts { get; set; }
}

public class WhatsAppMessage
{
    public string? From { get; set; }
    public string? Type { get; set; }
    public WhatsAppText? Text { get; set; }
}

public class WhatsAppText { public string? Body { get; set; } }

public class WhatsAppContact
{
    [JsonPropertyName("wa_id")] public string? WaId { get; set; }
    public WhatsAppProfile? Profile { get; set; }
}

public class WhatsAppProfile { public string? Name { get; set; } }

public class InstagramWebhookRoot
{
    public List<InstagramEntry>? Entry { get; set; }
}

public class InstagramEntry
{
    public List<InstagramMessagingEvent>? Messaging { get; set; }
}

public class InstagramMessagingEvent
{
    public InstagramSender? Sender { get; set; }
    public InstagramMessage? Message { get; set; }
}

public class InstagramSender { public string? Id { get; set; } }
public class InstagramMessage { public string? Text { get; set; } }
