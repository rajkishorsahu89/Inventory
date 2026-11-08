using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.Automation;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/automation/flows")]
[Authorize]
[RequireModule("CRM")]
public class AutomationFlowsController : ControllerBase
{
    private readonly IAutomationFlowService _service;
    private readonly ITenantContext _tenantContext;

    public AutomationFlowsController(IAutomationFlowService service, ITenantContext tenantContext)
    {
        _service = service;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    [RequirePermission("Automation.View")]
    public async Task<IActionResult> GetAll([FromQuery] string? channel, CancellationToken ct)
        => Ok(await _service.GetAll(channel, ct));

    [HttpGet("{id:guid}")]
    [RequirePermission("Automation.View")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var flow = await _service.GetById(id, ct);
        return flow is null ? NotFound() : Ok(flow);
    }

    [HttpPost]
    [RequirePermission("Automation.Manage")]
    public async Task<IActionResult> Create([FromBody] CreateAutomationFlowRequest request, CancellationToken ct)
    {
        var id = await _service.Create(_tenantContext.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("Automation.Manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAutomationFlowRequest request, CancellationToken ct)
    {
        await _service.Update(id, request, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/status")]
    [RequirePermission("Automation.Manage")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetFlowStatusRequest request, CancellationToken ct)
    {
        await _service.SetStatus(id, request.Status, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("Automation.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.Delete(id, ct);
        return NoContent();
    }
}
