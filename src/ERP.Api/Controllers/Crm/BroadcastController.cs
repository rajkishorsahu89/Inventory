using ERP.Modules.Crm.Application.Broadcast;
using ERP.Modules.Crm.Application.Broadcast.CreateBroadcast;
using ERP.Modules.Crm.Application.Broadcast.GetBroadcastById;
using ERP.Modules.Crm.Application.Broadcast.GetBroadcastRecipients;
using ERP.Modules.Crm.Application.Broadcast.GetBroadcasts;
using ERP.Modules.Crm.Application.Broadcast.RetryBroadcast;
using ERP.Modules.Crm.Application.Broadcast.SendBroadcast;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/broadcasts")]
[Authorize]
[RequireModule("CRM")]
public class BroadcastController : ControllerBase
{
    private readonly IMediator _mediator;

    public BroadcastController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<BroadcastDto>>> GetAll(CancellationToken ct) =>
        Ok(await _mediator.Send(new GetBroadcastsQuery(), ct));

    [HttpGet("{id:guid}")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<BroadcastDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetBroadcastByIdQuery(id), ct));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateBroadcastRequest req, CancellationToken ct)
    {
        var id = await _mediator.Send(new CreateBroadcastCommand(
            req.Name, req.Channel, req.TemplateId, req.TemplateName,
            req.Recipients.Select(r => new RecipientInput(r.Phone, r.ContactName, r.ContactId)).ToList(),
            req.ScheduledAt), ct);
        return Ok(id);
    }

    [HttpPost("{id:guid}/send")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Send(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new SendBroadcastCommand(id), ct);
        return Ok();
    }

    [HttpGet("{id:guid}/recipients")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<BroadcastRecipientDto>>> GetRecipients(Guid id, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetBroadcastRecipientsQuery(id), ct));

    [HttpPost("{id:guid}/retry")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Retry(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new RetryBroadcastCommand(id), ct);
        return Ok();
    }
}

public record CreateBroadcastRequest(
    string Name,
    string Channel,
    Guid TemplateId,
    string TemplateName,
    IReadOnlyList<RecipientRequest> Recipients,
    DateTime? ScheduledAt = null);

public record RecipientRequest(string Phone, string ContactName, Guid? ContactId = null);
