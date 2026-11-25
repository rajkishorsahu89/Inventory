using ERP.Modules.Crm.Application.Broadcast;
using ERP.Modules.Crm.Application.Broadcast.Automations;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/broadcast-automations")]
[Authorize]
[RequireModule("CRM")]
public class BroadcastAutomationsController : ControllerBase
{
    private readonly IMediator _mediator;
    public BroadcastAutomationsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<BroadcastAutomationDto>>> GetAll(CancellationToken ct) =>
        Ok(await _mediator.Send(new GetBroadcastAutomationsQuery(), ct));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<Guid>> Create([FromBody] CreateBroadcastAutomationRequest req, CancellationToken ct)
    {
        var id = await _mediator.Send(new CreateBroadcastAutomationCommand(req.Name, req.Channel, req.TriggerEvent, req.TemplateId, req.TemplateName, req.AgentScript), ct);
        return Ok(id);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CreateBroadcastAutomationRequest req, CancellationToken ct)
    {
        await _mediator.Send(new UpdateBroadcastAutomationCommand(id, req.Name, req.Channel, req.TriggerEvent, req.TemplateId, req.TemplateName, req.AgentScript), ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/active")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] SetActiveRequest req, CancellationToken ct)
    {
        await _mediator.Send(new SetBroadcastAutomationActiveCommand(id, req.IsActive), ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteBroadcastAutomationCommand(id), ct);
        return NoContent();
    }

    [HttpPost("fire")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Fire([FromBody] FireAutomationRequest req, CancellationToken ct)
    {
        if (!Enum.TryParse<ERP.Modules.Crm.Domain.Broadcast.AutomationTriggerEvent>(req.TriggerEvent, out var trigger))
            return BadRequest($"Unknown trigger event: {req.TriggerEvent}");
        await _mediator.Send(new FireBroadcastAutomationCommand(trigger, req.ContactPhone, req.ContactName, req.ContactId), ct);
        return Ok();
    }
}

public record CreateBroadcastAutomationRequest(string Name, string Channel, string TriggerEvent, Guid TemplateId, string TemplateName, string? AgentScript);
public record SetActiveRequest(bool IsActive);
public record FireAutomationRequest(string TriggerEvent, string ContactPhone, string ContactName, Guid? ContactId);
