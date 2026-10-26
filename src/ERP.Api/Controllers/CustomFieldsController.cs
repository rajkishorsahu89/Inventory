using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.CustomFields.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/custom-fields")]
[Authorize]
public class CustomFieldsController : ControllerBase
{
    private readonly ICustomFieldsService _customFields;
    private readonly ITenantContext _tenant;

    public CustomFieldsController(ICustomFieldsService customFields, ITenantContext tenant)
    {
        _customFields = customFields;
        _tenant = tenant;
    }

    [HttpGet("definitions")]
    public async Task<IActionResult> GetDefinitions([FromQuery] string? entityType, CancellationToken ct)
        => Ok(await _customFields.GetDefinitions(entityType, ct));

    [HttpPost("definitions")]
    public async Task<IActionResult> CreateDefinition([FromBody] CreateDefinitionRequest request, CancellationToken ct)
        => Ok(new { id = await _customFields.CreateDefinition(_tenant.TenantId, request, ct) });

    [HttpPut("definitions/{id:guid}")]
    public async Task<IActionResult> UpdateDefinition(Guid id, [FromBody] UpdateDefinitionRequest request, CancellationToken ct)
    {
        await _customFields.UpdateDefinition(id, request, ct);
        return NoContent();
    }

    [HttpPost("definitions/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleDefinition(Guid id, CancellationToken ct)
    {
        await _customFields.ToggleDefinition(id, ct);
        return NoContent();
    }

    [HttpDelete("definitions/{id:guid}")]
    public async Task<IActionResult> DeleteDefinition(Guid id, CancellationToken ct)
    {
        await _customFields.DeleteDefinition(id, ct);
        return NoContent();
    }

    [HttpGet("values/{entityType}/{entityId:guid}")]
    public async Task<IActionResult> GetValues(string entityType, Guid entityId, CancellationToken ct)
        => Ok(await _customFields.GetValues(entityType, entityId, ct));

    [HttpPost("values/{entityType}/{entityId:guid}")]
    public async Task<IActionResult> UpsertValue(string entityType, Guid entityId, [FromBody] UpsertValueRequest request, CancellationToken ct)
    {
        await _customFields.UpsertValue(_tenant.TenantId, entityType, entityId, request, ct);
        return NoContent();
    }
}
