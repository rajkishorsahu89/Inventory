using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Crm.Application.EmailSequences;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Crm;

[ApiController]
[Route("api/crm/sequences")]
[Authorize]
[RequireModule("CRM")]
public class EmailSequencesController : ControllerBase
{
    private readonly IEmailSequenceService _service;
    private readonly ITenantContext _tenantContext;

    public EmailSequencesController(IEmailSequenceService service, ITenantContext tenantContext)
    {
        _service = service;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _service.GetAll(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var seq = await _service.GetById(id, ct);
        return seq is null ? NotFound() : Ok(seq);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSequenceRequest request, CancellationToken ct)
    {
        var id = await _service.Create(_tenantContext.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSequenceRequest request, CancellationToken ct)
    {
        await _service.Update(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/steps")]
    public async Task<IActionResult> AddStep(Guid id, [FromBody] AddStepRequest request, CancellationToken ct)
    {
        await _service.AddStep(id, request.DayOffset, request.Subject, request.Body, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/steps/{stepId:guid}")]
    public async Task<IActionResult> RemoveStep(Guid id, Guid stepId, CancellationToken ct)
    {
        await _service.RemoveStep(id, stepId, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.Delete(id, ct);
        return NoContent();
    }
}

public record AddStepRequest(int DayOffset, string Subject, string Body);
