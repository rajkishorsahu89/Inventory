using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.AiCalls;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/ai-call-agents")]
[Authorize]
[RequireModule("CRM")]
public class AiCallAgentsController : ControllerBase
{
    private readonly IAiCallAgentService _service;
    private readonly ITenantContext _tenantContext;

    public AiCallAgentsController(IAiCallAgentService service, ITenantContext tenantContext)
    {
        _service = service;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    [RequirePermission("AiCallAgent.View")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _service.GetAll(ct));

    [HttpGet("{id:guid}")]
    [RequirePermission("AiCallAgent.View")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var agent = await _service.GetById(id, ct);
        return agent is null ? NotFound() : Ok(agent);
    }

    [HttpPost]
    [RequirePermission("AiCallAgent.Manage")]
    public async Task<IActionResult> Create([FromBody] CreateAiCallAgentRequest request, CancellationToken ct)
    {
        var id = await _service.Create(_tenantContext.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("AiCallAgent.Manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAiCallAgentRequest request, CancellationToken ct)
    {
        await _service.Update(id, request, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/status")]
    [RequirePermission("AiCallAgent.Manage")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetAgentStatusRequest request, CancellationToken ct)
    {
        await _service.SetStatus(id, request.Status, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("AiCallAgent.Manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.Delete(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/logs")]
    [RequirePermission("AiCallAgent.View")]
    public async Task<IActionResult> GetLogs(Guid id, CancellationToken ct)
        => Ok(await _service.GetLogs(id, ct));
}
