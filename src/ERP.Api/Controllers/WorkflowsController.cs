using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Workflows.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/workflows")]
[Authorize]
[RequireModule("WORKFLOWS")]
[RequirePermission("Workflow.View")]
public class WorkflowsController : ControllerBase
{
    private readonly IWorkflowsService _workflows;
    private readonly ITenantContext _tenant;

    public WorkflowsController(IWorkflowsService workflows, ITenantContext tenant)
    {
        _workflows = workflows;
        _tenant = tenant;
    }

    [HttpGet("definitions")]
    public async Task<IActionResult> GetDefinitions(CancellationToken ct)
        => Ok(await _workflows.GetDefinitions(ct));

    [HttpGet("definitions/{id:guid}")]
    public async Task<IActionResult> GetDefinition(Guid id, CancellationToken ct)
    {
        var d = await _workflows.GetDefinition(id, ct);
        return d is null ? NotFound() : Ok(d);
    }

    [HttpPost("definitions")]
    public async Task<IActionResult> CreateDefinition([FromBody] CreateWorkflowDefinitionRequest request, CancellationToken ct)
        => Ok(new { id = await _workflows.CreateDefinition(_tenant.TenantId, request, ct) });

    [HttpPut("definitions/{id:guid}")]
    public async Task<IActionResult> UpdateDefinition(Guid id, [FromBody] UpdateWorkflowDefinitionRequest request, CancellationToken ct)
    {
        await _workflows.UpdateDefinition(id, request, ct);
        return NoContent();
    }

    [HttpPost("definitions/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleDefinition(Guid id, CancellationToken ct)
    {
        await _workflows.ToggleDefinition(id, ct);
        return NoContent();
    }

    [HttpDelete("definitions/{id:guid}")]
    public async Task<IActionResult> DeleteDefinition(Guid id, CancellationToken ct)
    {
        await _workflows.DeleteDefinition(id, ct);
        return NoContent();
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending([FromQuery] string approverId, CancellationToken ct)
        => Ok(await _workflows.GetPendingInstances(approverId, ct));

    [HttpGet("instances/{id:guid}")]
    public async Task<IActionResult> GetInstance(Guid id, CancellationToken ct)
    {
        var i = await _workflows.GetInstance(id, ct);
        return i is null ? NotFound() : Ok(i);
    }

    [HttpPost("instances")]
    public async Task<IActionResult> StartWorkflow([FromBody] StartWorkflowRequest request, CancellationToken ct)
    {
        var id = await _workflows.StartWorkflow(_tenant.TenantId, request.EntityType, request.EntityId, request.Amount, ct);
        return id is null ? Ok(new { started = false }) : Ok(new { started = true, id });
    }

    [HttpPost("instances/{id:guid}/decide")]
    public async Task<IActionResult> Decide(Guid id, [FromBody] DecideWithActorRequest request, CancellationToken ct)
    {
        await _workflows.Decide(id, request.ActorId, new DecideRequest(request.Decision, request.Notes), ct);
        return NoContent();
    }
}

public record StartWorkflowRequest(string EntityType, Guid EntityId, decimal? Amount);
public record DecideWithActorRequest(string ActorId, string Decision, string? Notes);
