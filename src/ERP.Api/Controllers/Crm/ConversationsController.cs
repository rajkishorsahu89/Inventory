using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Application.Conversations.AssignConversation;
using ERP.Modules.Crm.Application.Conversations.BulkUpdateConversations;
using ERP.Modules.Crm.Application.Conversations.CloseConversation;
using ERP.Modules.Crm.Application.Conversations.DeleteConversation;
using ERP.Modules.Crm.Application.Conversations.MergeConversations;
using ERP.Modules.Crm.Application.Conversations.SnoozeConversation;
using ERP.Modules.Crm.Application.Conversations.ReopenConversation;
using ERP.Modules.Crm.Application.Conversations.StartConversation;
using ERP.Modules.Crm.Application.Conversations.GetAgentWorkload;
using ERP.Modules.Crm.Application.Conversations.GetConversation;
using ERP.Modules.Crm.Application.Conversations.GetConversationProfile;
using ERP.Modules.Crm.Application.Conversations.GetConversations;
using ERP.Modules.Crm.Application.Conversations.GetInboxAnalytics;
using ERP.Modules.Crm.Application.Conversations.AssignmentRules;
using ERP.Modules.Crm.Application.Conversations.Labels;
using ERP.Modules.Crm.Application.Conversations.LinkConversation;
using ERP.Modules.Crm.Application.Conversations.RecordCsat;
using ERP.Modules.Crm.Application.Conversations.RecordInboundMessage;
using ERP.Modules.Crm.Application.Conversations.SearchMessages;
using ERP.Modules.Crm.Application.Conversations.SendMessage;
using ERP.Modules.Crm.Application.Conversations.UpdateDeliveryStatus;
using ERP.Modules.Crm.Application.InboxSettings;
using ERP.Modules.Crm.Application.InboxSettings.GetInboxSettings;
using ERP.Modules.Crm.Application.InboxSettings.SaveInboxSetting;
using ERP.Modules.Crm.Application.WhatsAppTemplates.DeleteWhatsAppTemplate;
using ERP.Modules.Crm.Application.WhatsAppTemplates.GetWhatsAppTemplates;
using ERP.Modules.Crm.Application.WhatsAppTemplates.SaveWhatsAppTemplate;
using ERP.Modules.Crm.Application.WhatsAppTemplates.SyncWhatsAppTemplates;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Platform.Authorization;
using ERP.Platform.Users;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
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
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> GetAll(
        [FromQuery] string? q,
        CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetConversationsQuery(q), cancellationToken));

    [HttpGet("{id:guid}")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<ConversationDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetConversationQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id:guid}/messages")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<MessageDto>> SendMessage(Guid id, [FromBody] SendMessageRequest req, CancellationToken cancellationToken)
    {
        var msg = await _mediator.Send(new SendMessageCommand(
            id, req.Body, "Agent",
            req.AttachmentUrl, req.AttachmentType,
            req.IsNote,
            req.TemplateId), cancellationToken);
        return Ok(msg);
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CloseConversationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reopen")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Reopen(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ReopenConversationCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpPost("start")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<ConversationDetailDto>> Start(
        [FromBody] StartConversationRequest req, CancellationToken cancellationToken)
    {
        var agentName = ((User.FindFirst("given_name")?.Value ?? "") + " " + (User.FindFirst("family_name")?.Value ?? "")).Trim();
        if (string.IsNullOrWhiteSpace(agentName)) agentName = "Agent";
        var result = await _mediator.Send(
            new StartConversationCommand(req.Channel, req.ExternalId, req.ContactName, req.Body, agentName),
            cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/snooze")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Snooze(Guid id, [FromBody] SnoozeRequest req, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SnoozeConversationCommand(id, req.Until), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/merge")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Merge(Guid id, [FromBody] MergeRequest req, CancellationToken cancellationToken)
    {
        var agentName = ((User.FindFirst("given_name")?.Value ?? "") + " " + (User.FindFirst("family_name")?.Value ?? "")).Trim();
        if (string.IsNullOrWhiteSpace(agentName)) agentName = "Agent";
        await _mediator.Send(new MergeConversationsCommand(id, req.TargetId, agentName), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/assign")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest req, CancellationToken cancellationToken)
    {
        await _mediator.Send(new AssignConversationCommand(id, req.AgentId, req.AgentName), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/link")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Link(Guid id, [FromBody] LinkRequest req, CancellationToken cancellationToken)
    {
        await _mediator.Send(new LinkConversationCommand(id, req.ContactId, req.LeadId), cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:guid}/profile")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<ConversationProfileDto>> GetProfile(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetConversationProfileQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("bulk")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<int>> Bulk([FromBody] BulkUpdateRequest req, CancellationToken cancellationToken)
    {
        var updated = await _mediator.Send(
            new BulkUpdateConversationsCommand(req.Ids, req.Action, req.AgentId, req.AgentName),
            cancellationToken);
        return Ok(updated);
    }

    [HttpGet("search")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<MessageSearchResultDto>>> Search(
        [FromQuery] string q, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new SearchMessagesQuery(q), cancellationToken));

    [HttpPost("{id:guid}/labels/{labelId:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> AddLabel(Guid id, Guid labelId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ManageConversationLabelCommand(id, labelId, Add: true), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}/labels/{labelId:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> RemoveLabel(Guid id, Guid labelId, CancellationToken cancellationToken)
    {
        await _mediator.Send(new ManageConversationLabelCommand(id, labelId, Add: false), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/csat")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> RecordCsat(Guid id, [FromBody] CsatRequest req, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RecordCsatCommand(id, req.Score), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteConversationCommand(id), cancellationToken);
        return NoContent();
    }
}

// ─── Inbox Labels ─────────────────────────────────────────────────────────

[ApiController]
[Route("api/crm/inbox/labels")]
[Authorize]
[RequireModule("CRM")]
public class InboxLabelsController : ControllerBase
{
    private readonly IMediator _mediator;

    public InboxLabelsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<ConversationLabelDto>>> GetAll(CancellationToken ct)
        => Ok(await _mediator.Send(new GetLabelsQuery(), ct));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<ConversationLabelDto>> Upsert([FromBody] UpsertLabelRequest req, CancellationToken ct)
        => Ok(await _mediator.Send(new UpsertLabelCommand(req.Id, req.Name, req.Color), ct));

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteLabelCommand(id), ct);
        return NoContent();
    }
}

// ─── Agents ────────────────────────────────────────────────────────────────

[ApiController]
[Route("api/crm/agents")]
[Authorize]
[RequireModule("CRM")]
public class CrmAgentsController : ControllerBase
{
    private readonly IUserService _users;
    private readonly ITenantContext _tenant;

    public CrmAgentsController(IUserService users, ITenantContext tenant)
    {
        _users = users;
        _tenant = tenant;
    }

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<AgentDto>>> GetAll(CancellationToken ct)
    {
        var users = await _users.GetUsersWithPermission(_tenant.TenantId, "Lead.View", ct);
        var agents = users
            .Where(u => u.IsActive)
            .Select(u => new AgentDto(u.Id, $"{u.FirstName} {u.LastName}".Trim(), u.Email))
            .OrderBy(a => a.Name)
            .ToList();
        return Ok(agents);
    }
}

// ─── WhatsApp Templates ────────────────────────────────────────────────────

[ApiController]
[Route("api/crm/whatsapp-templates")]
[Authorize]
[RequireModule("CRM")]
public class WhatsAppTemplatesController : ControllerBase
{
    private readonly IMediator _mediator;

    public WhatsAppTemplatesController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<ERP.Modules.Crm.Application.WhatsAppTemplates.WhatsAppTemplateDto>>> GetAll(
        [FromQuery] string? channel, CancellationToken ct)
        => Ok(await _mediator.Send(new GetWhatsAppTemplatesQuery(channel), ct));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<ERP.Modules.Crm.Application.WhatsAppTemplates.WhatsAppTemplateDto>> Save(
        [FromBody] SaveTemplateRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(new SaveWhatsAppTemplateCommand(
            req.Id, req.Channel ?? "WhatsApp", req.Name, req.Language, req.Category, req.BodyText, req.IsActive), ct);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteWhatsAppTemplateCommand(id), ct);
        return NoContent();
    }

    [HttpPost("sync")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<SyncWhatsAppTemplatesResult>> Sync(
        [FromQuery] string channel = "WhatsApp", CancellationToken ct = default)
    {
        var result = await _mediator.Send(new SyncWhatsAppTemplatesCommand(channel), ct);
        return Ok(result);
    }
}

// ─── Inbox Analytics ──────────────────────────────────────────────────────

[ApiController]
[Route("api/crm/inbox/analytics")]
[Authorize]
[RequireModule("CRM")]
public class InboxAnalyticsController : ControllerBase
{
    private readonly IMediator _mediator;

    public InboxAnalyticsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<InboxAnalyticsDto>> Get(
        [FromQuery] int days = 30, CancellationToken ct = default)
        => Ok(await _mediator.Send(new GetInboxAnalyticsQuery(days), ct));
}

// ─── Inbox Workload ────────────────────────────────────────────────────────

[ApiController]
[Route("api/crm/inbox/workload")]
[Authorize]
[RequireModule("CRM")]
public class InboxWorkloadController : ControllerBase
{
    private readonly IMediator _mediator;

    public InboxWorkloadController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<AgentWorkloadDto>>> Get(CancellationToken ct)
        => Ok(await _mediator.Send(new GetAgentWorkloadQuery(), ct));
}

// ─── Inbox Settings ────────────────────────────────────────────────────────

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
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Save(string channel, [FromBody] SaveInboxSettingRequest req, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SaveInboxSettingCommand(
            channel, req.IsEnabled, req.AccessToken, req.AppSecret, req.WebhookVerifyToken,
            req.PhoneNumberId, req.WabaId, req.PageId, req.SmtpHost, req.SmtpPort, req.SmtpUseSsl,
            req.SmtpUser, req.SmtpPassword, req.FromAddress, req.FromName
        ), cancellationToken);
        return NoContent();
    }
}

// ─── Auto-Assignment Rules ─────────────────────────────────────────────────

[ApiController]
[Route("api/crm/inbox/assignment-rules")]
[Authorize]
[RequireModule("CRM")]
public class AssignmentRulesController : ControllerBase
{
    private readonly IMediator _mediator;
    public AssignmentRulesController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<AssignmentRuleDto>>> GetAll(CancellationToken ct)
        => Ok(await _mediator.Send(new GetAssignmentRulesQuery(), ct));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<AssignmentRuleDto>> Upsert(
        [FromBody] UpsertAssignmentRuleRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(new UpsertAssignmentRuleCommand(
            req.Id, req.Channel, req.Strategy, req.Priority, req.IsActive,
            req.DirectAgentId, req.DirectAgentName,
            req.AgentPool?.Select(a => new AssignmentRuleAgentDto(a.AgentId, a.AgentName)).ToList()
                ?? new List<AssignmentRuleAgentDto>()), ct);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteAssignmentRuleCommand(id), ct);
        return NoContent();
    }
}

public record SnoozeRequest(DateTime? Until);

public record UpsertAssignmentRuleRequest(
    Guid? Id, string? Channel, string Strategy, int Priority, bool IsActive,
    Guid? DirectAgentId, string? DirectAgentName,
    List<AgentPoolEntry>? AgentPool);

public record AgentPoolEntry(Guid AgentId, string AgentName);

// ─── Webhook Controller ────────────────────────────────────────────────────

[ApiController]
[Route("api/webhooks")]
public class InboxWebhooksController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ERP.Modules.Crm.Domain.InboxSettings.IInboxChannelSettingRepository _settings;
    private readonly IWhatsAppMediaService _mediaService;

    public InboxWebhooksController(
        IMediator mediator,
        ERP.Modules.Crm.Domain.InboxSettings.IInboxChannelSettingRepository settings,
        IWhatsAppMediaService mediaService)
    {
        _mediator = mediator;
        _settings = settings;
        _mediaService = mediaService;
    }

    // ── WhatsApp ────────────────────────────────────────────────────────────

    [HttpGet("whatsapp")]
    public async Task<IActionResult> WhatsAppVerify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.challenge")] string? challenge,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        CancellationToken ct)
    {
        var setting = await _settings.GetByChannelForWebhookAsync(Channel.WhatsApp, ct);
        if (setting is null || setting.WebhookVerifyToken != verifyToken || mode != "subscribe")
            return Forbid();
        return Content(challenge ?? "", "text/plain");
    }

    [HttpPost("whatsapp")]
    public async Task<IActionResult> WhatsAppInbound(CancellationToken ct)
    {
        if (!await VerifyMetaSignature(Channel.WhatsApp, ct))
            return Forbid();

        // Inject tenant so TenantContext works for the unauthenticated webhook request
        var webhookSetting = await _settings.GetByChannelForWebhookAsync(Channel.WhatsApp, ct);
        if (webhookSetting is null) return Ok(); // channel disabled
        SetTenantFromSetting(webhookSetting.TenantId);

        using var reader = new StreamReader(Request.Body);
        var json = await reader.ReadToEndAsync(ct);
        var root = JsonSerializer.Deserialize<WhatsAppWebhookRoot>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        // Always return 200 to Meta — failures must not trigger retries that cause duplicate messages
        try
        {
            foreach (var entry in root?.Entry ?? [])
            foreach (var change in entry.Changes ?? [])
            {
                var val = change.Value;

                // Handle inbound messages
                if (val?.Messages != null)
                {
                    var setting = await _settings.GetByChannelForWebhookAsync(Channel.WhatsApp, ct);
                    foreach (var msg in val.Messages)
                    {
                        string body = "";
                        string? attachmentUrl = null;
                        string? attachmentType = null;
                        string? buttonPayload = null;

                        if (msg.Type == "text")
                        {
                            body = msg.Text?.Body ?? "";
                        }
                        else if (msg.Type is "image" or "video" or "audio" or "document")
                        {
                            var mediaId = msg.Type switch
                            {
                                "image"    => msg.Image?.Id,
                                "video"    => msg.Video?.Id,
                                "audio"    => msg.Audio?.Id,
                                "document" => msg.Document?.Id,
                                _ => null
                            };
                            body = msg.Type switch
                            {
                                "image"    => msg.Image?.Caption ?? "",
                                "document" => msg.Document?.Caption ?? msg.Document?.Filename ?? "",
                                _ => ""
                            };

                            if (mediaId != null && setting?.AccessToken != null)
                            {
                                var media = await _mediaService.DownloadAndSaveAsync(mediaId, setting.AccessToken, ct);
                                if (media != null)
                                {
                                    attachmentUrl = media.Value.LocalUrl;
                                    attachmentType = media.Value.AttachmentType;
                                }
                            }
                        }
                        else if (msg.Type == "button")
                        {
                            // Quick reply button tap on a template message
                            body = msg.Button?.Text ?? msg.Button?.Payload ?? "";
                            buttonPayload = msg.Button?.Payload ?? msg.Button?.Text;
                        }
                        else if (msg.Type == "interactive")
                        {
                            if (msg.Interactive?.Type == "button_reply")
                            {
                                body = msg.Interactive.ButtonReply?.Title ?? "";
                                buttonPayload = msg.Interactive.ButtonReply?.Id ?? msg.Interactive.ButtonReply?.Title;
                            }
                            else if (msg.Interactive?.Type == "list_reply")
                            {
                                body = msg.Interactive.ListReply?.Title ?? "";
                                buttonPayload = msg.Interactive.ListReply?.Id ?? msg.Interactive.ListReply?.Title;
                            }
                            else continue;
                        }
                        else continue;

                        var name = val.Contacts?.FirstOrDefault(c => c.WaId == msg.From)?.Profile?.Name ?? msg.From ?? "Unknown";
                        await _mediator.Send(
                            new RecordInboundMessageCommand(Channel.WhatsApp, msg.From!, name, body, attachmentUrl, attachmentType, msg.Id, buttonPayload),
                            ct);
                    }
                }

                // Handle delivery status updates
                if (val?.Statuses != null)
                {
                    foreach (var status in val.Statuses)
                    {
                        if (status.Id is null || status.Status is null) continue;
                        var errorCode = status.Errors?.FirstOrDefault()?.Code;
                        await _mediator.Send(
                            new UpdateDeliveryStatusCommand(status.Id, status.Status, errorCode),
                            ct);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Log but swallow — Meta must receive 200 or it will retry and cause duplicates
            HttpContext.RequestServices
                .GetService<Microsoft.Extensions.Logging.ILogger<InboxWebhooksController>>()
                ?.LogError(ex, "Error processing WhatsApp webhook payload");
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
        var setting = await _settings.GetByChannelForWebhookAsync(Channel.Instagram, ct);
        if (setting is null || setting.WebhookVerifyToken != verifyToken || mode != "subscribe")
            return Forbid();
        return Content(challenge ?? "", "text/plain");
    }

    [HttpPost("instagram")]
    public async Task<IActionResult> InstagramInbound(CancellationToken ct)
    {
        if (!await VerifyMetaSignature(Channel.Instagram, ct))
            return Forbid();

        var webhookSetting = await _settings.GetByChannelForWebhookAsync(Channel.Instagram, ct);
        if (webhookSetting is null) return Ok();
        SetTenantFromSetting(webhookSetting.TenantId);

        using var reader = new StreamReader(Request.Body);
        var json = await reader.ReadToEndAsync(ct);
        var root = JsonSerializer.Deserialize<InstagramWebhookRoot>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        foreach (var entry in root?.Entry ?? [])
        {
            // ── Direct messages ─────────────────────────────────────────────
            foreach (var ev in entry.Messaging ?? [])
            {
                if (ev.Message?.Text is null) continue;
                var senderId = ev.Sender?.Id;
                // Skip messages with no valid sender PSID — can't reply without it
                if (string.IsNullOrWhiteSpace(senderId)) continue;
                await _mediator.Send(
                    new RecordInboundMessageCommand(Channel.Instagram, senderId, senderId, ev.Message.Text),
                    ct);
            }

            // ── Post comments & story mentions (feed/mentions changes) ──────
            foreach (var change in entry.Changes ?? [])
            {
                if (change.Field == "comments" && change.Value?.From?.Id is { } commenterId)
                {
                    var body = change.Value.Message ?? "";
                    var name = change.Value.From.Name ?? commenterId;
                    // Use commenterId as ExternalId so each commenter gets one conversation
                    await _mediator.Send(
                        new RecordInboundMessageCommand(Channel.Instagram, commenterId, name, $"[comment] {body}"),
                        ct);
                }
                else if (change.Field == "mentions")
                {
                    var mediaId = change.Value?.MediaId ?? "story";
                    await _mediator.Send(
                        new RecordInboundMessageCommand(Channel.Instagram, mediaId, "Story Mention", "[story mention]"),
                        ct);
                }
            }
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

    // Injects TenantId as a "tid" claim so TenantContext works for unauthenticated webhook requests.
    private void SetTenantFromSetting(Guid tenantId)
    {
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim("tid", tenantId.ToString()));
        HttpContext.User = new ClaimsPrincipal(identity);
    }

    private async Task<bool> VerifyMetaSignature(Channel channel, CancellationToken ct)
    {
        if (!Request.Headers.TryGetValue("X-Hub-Signature-256", out var sigHeader))
            return false;

        var setting = await _settings.GetByChannelForWebhookAsync(channel, ct);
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

public record SendMessageRequest(
    string Body,
    string? AttachmentUrl = null,
    string? AttachmentType = null,
    bool IsNote = false,
    Guid? TemplateId = null);

public record StartConversationRequest(string Channel, string ExternalId, string ContactName, string Body);
public record MergeRequest(Guid TargetId);
public record AssignRequest(Guid? AgentId, string? AgentName);
public record LinkRequest(Guid? ContactId, Guid? LeadId);
public record BulkUpdateRequest(IReadOnlyList<Guid> Ids, string Action, Guid? AgentId = null, string? AgentName = null);
public record CsatRequest(int Score);
public record UpsertLabelRequest(Guid? Id, string Name, string Color);

public record SaveTemplateRequest(
    Guid? Id,
    string? Channel,
    string Name,
    string Language,
    string Category,
    string BodyText,
    bool IsActive = true);

public record SaveInboxSettingRequest(
    bool IsEnabled,
    string? AccessToken,
    string? AppSecret,
    string? WebhookVerifyToken,
    string? PhoneNumberId,
    string? WabaId,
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
    public List<WhatsAppStatus>? Statuses { get; set; }
}

public class WhatsAppMessage
{
    public string? Id { get; set; }
    public string? From { get; set; }
    public string? Type { get; set; }
    public WhatsAppText? Text { get; set; }
    public WhatsAppMediaPayload? Image { get; set; }
    public WhatsAppMediaPayload? Video { get; set; }
    public WhatsAppMediaPayload? Audio { get; set; }
    public WhatsAppDocumentPayload? Document { get; set; }
    public WhatsAppButtonPayload? Button { get; set; }
    public WhatsAppInteractivePayload? Interactive { get; set; }
}

public class WhatsAppButtonPayload
{
    public string? Payload { get; set; }
    public string? Text { get; set; }
}

public class WhatsAppInteractivePayload
{
    public string? Type { get; set; }
    [JsonPropertyName("button_reply")] public WhatsAppButtonReply? ButtonReply { get; set; }
    [JsonPropertyName("list_reply")] public WhatsAppListReply? ListReply { get; set; }
}

public class WhatsAppButtonReply { public string? Id { get; set; } public string? Title { get; set; } }
public class WhatsAppListReply { public string? Id { get; set; } public string? Title { get; set; } public string? Description { get; set; } }

public class WhatsAppMediaPayload
{
    public string? Id { get; set; }
    [JsonPropertyName("mime_type")] public string? MimeType { get; set; }
    public string? Caption { get; set; }
}

public class WhatsAppDocumentPayload : WhatsAppMediaPayload
{
    public string? Filename { get; set; }
}

public class WhatsAppStatus
{
    public string? Id { get; set; }
    public string? Status { get; set; }
    [JsonPropertyName("recipient_id")] public string? RecipientId { get; set; }
    public List<WhatsAppStatusError>? Errors { get; set; }
}

public class WhatsAppStatusError
{
    public int Code { get; set; }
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
    public List<InstagramChange>? Changes { get; set; }
}

public class InstagramChange
{
    public string? Field { get; set; }
    public InstagramChangeValue? Value { get; set; }
}

public class InstagramChangeValue
{
    public InstagramFrom? From { get; set; }
    public string? Message { get; set; }
    [JsonPropertyName("media_id")] public string? MediaId { get; set; }
}

public class InstagramFrom
{
    public string? Id { get; set; }
    public string? Name { get; set; }
}

public class InstagramMessagingEvent
{
    public InstagramSender? Sender { get; set; }
    public InstagramMessage? Message { get; set; }
}

public class InstagramSender { public string? Id { get; set; } }
public class InstagramMessage { public string? Text { get; set; } }
