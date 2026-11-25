using ERP.Modules.Crm.Application.AudienceSegments;
using ERP.Modules.Crm.Application.AudienceSegments.CreateSegment;
using ERP.Modules.Crm.Application.AudienceSegments.DeleteSegment;
using ERP.Modules.Crm.Application.AudienceSegments.GetSegmentMembers;
using ERP.Modules.Crm.Application.AudienceSegments.GetSegments;
using ERP.Modules.Crm.Application.AudienceSegments.SetSegmentMembers;
using ERP.Modules.Crm.Application.AudienceSegments.UpdateSegment;
using ERP.Platform.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/audience-segments")]
[Authorize]
[RequireModule("CRM")]
public class AudienceSegmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public AudienceSegmentsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<AudienceSegmentDto>>> GetAll(CancellationToken ct) =>
        Ok(await _mediator.Send(new GetSegmentsQuery(), ct));

    [HttpPost]
    [RequirePermission("Lead.Manage")]
    public async Task<ActionResult<Guid>> Create(CreateSegmentRequest req, CancellationToken ct)
    {
        var id = await _mediator.Send(new CreateSegmentCommand(req.Name, req.Description ?? ""), ct);
        return Ok(id);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Update(Guid id, UpdateSegmentRequest req, CancellationToken ct)
    {
        await _mediator.Send(new UpdateSegmentCommand(id, req.Name, req.Description ?? ""), ct);
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteSegmentCommand(id), ct);
        return Ok();
    }

    [HttpGet("{id:guid}/members")]
    [RequirePermission("Lead.View")]
    public async Task<ActionResult<IReadOnlyList<AudienceSegmentMemberDto>>> GetMembers(Guid id, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetSegmentMembersQuery(id), ct));

    [HttpPut("{id:guid}/members")]
    [RequirePermission("Lead.Manage")]
    public async Task<IActionResult> SetMembers(Guid id, SetMembersRequest req, CancellationToken ct)
    {
        var members = req.Members.Select(m => new MemberInput(m.Phone, m.ContactName, m.ContactId)).ToList();
        await _mediator.Send(new SetSegmentMembersCommand(id, members), ct);
        return Ok();
    }
}

public record CreateSegmentRequest(string Name, string? Description);
public record UpdateSegmentRequest(string Name, string? Description);
public record MemberRequest(string Phone, string ContactName, Guid? ContactId = null);
public record SetMembersRequest(IReadOnlyList<MemberRequest> Members);
