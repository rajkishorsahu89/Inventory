using ERP.Modules.Crm.Application.CannedResponses;
using ERP.Modules.Crm.Application.CannedResponses.DeleteCannedResponse;
using ERP.Modules.Crm.Application.CannedResponses.GetCannedResponses;
using ERP.Modules.Crm.Application.CannedResponses.SaveCannedResponse;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/canned-responses")]
[Authorize]
[RequireModule("CRM")]
public class CannedResponsesController : ControllerBase
{
    private readonly IMediator _mediator;
    public CannedResponsesController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<CannedResponseDto>>> GetAll(
        [FromQuery] string? channel, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetCannedResponsesQuery(channel), cancellationToken));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<CannedResponseDto>> Create(
        [FromBody] CannedResponseRequest req, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SaveCannedResponseCommand(null, req.Title, req.Body, req.Channel), cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<CannedResponseDto>> Update(
        Guid id, [FromBody] CannedResponseRequest req, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SaveCannedResponseCommand(id, req.Title, req.Body, req.Channel), cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteCannedResponseCommand(id), cancellationToken);
        return NoContent();
    }
}

public record CannedResponseRequest(string Title, string Body, string? Channel);
