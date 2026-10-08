using ERP.Modules.Crm.Application.Conversations;
using ERP.Modules.Crm.Application.Conversations.CloseConversation;
using ERP.Modules.Crm.Application.Conversations.GetConversation;
using ERP.Modules.Crm.Application.Conversations.GetConversations;
using ERP.Modules.Crm.Application.Conversations.RecordInboundMessage;
using ERP.Modules.Crm.Application.Conversations.SendMessage;
using ERP.Modules.Crm.Domain.Conversations;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
        var agentName = "Agent";
        var msg = await _mediator.Send(new SendMessageCommand(id, req.Body, agentName), cancellationToken);
        return Ok(msg);
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission("Lead.Edit")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new CloseConversationCommand(id), cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/webhooks")]
public class InboxWebhooksController : ControllerBase
{
    private readonly IMediator _mediator;

    public InboxWebhooksController(IMediator mediator) => _mediator = mediator;

    [HttpPost("whatsapp")]
    public async Task<IActionResult> WhatsApp([FromBody] InboundWebhookPayload payload, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RecordInboundMessageCommand(
            Channel.WhatsApp, payload.From, payload.SenderName, payload.Body), cancellationToken);
        return Ok();
    }

    [HttpPost("instagram")]
    public async Task<IActionResult> Instagram([FromBody] InboundWebhookPayload payload, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RecordInboundMessageCommand(
            Channel.Instagram, payload.From, payload.SenderName, payload.Body), cancellationToken);
        return Ok();
    }

    [HttpPost("email")]
    public async Task<IActionResult> Email([FromBody] InboundWebhookPayload payload, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RecordInboundMessageCommand(
            Channel.Email, payload.From, payload.SenderName, payload.Body), cancellationToken);
        return Ok();
    }
}

public record SendMessageRequest(string Body);

public record InboundWebhookPayload(string From, string SenderName, string Body);
