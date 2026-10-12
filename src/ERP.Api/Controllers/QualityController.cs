using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Quality.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/quality")]
[Authorize]
[RequireModule("QUALITY")]
public class QualityController : ControllerBase
{
    private readonly IQualityService _quality;
    private readonly ITenantContext _tenant;

    public QualityController(IQualityService quality, ITenantContext tenant)
    {
        _quality = quality; _tenant = tenant;
    }

    [HttpGet("inspections")]
    public async Task<IActionResult> GetInspections(CancellationToken ct) => Ok(await _quality.GetInspections(ct));

    [HttpGet("inspections/{id:guid}")]
    public async Task<IActionResult> GetInspection(Guid id, CancellationToken ct)
    {
        var inspection = await _quality.GetInspection(id, ct);
        return inspection is null ? NotFound() : Ok(inspection);
    }

    [HttpPost("inspections")]
    public async Task<IActionResult> CreateInspection([FromBody] CreateInspectionRequest request, CancellationToken ct)
        => Ok(new { id = await _quality.CreateInspection(_tenant.TenantId, request, ct) });

    [HttpPost("inspections/{id:guid}/close")]
    public async Task<IActionResult> CloseInspection(Guid id, [FromBody] CloseInspectionRequest request, CancellationToken ct)
    {
        await _quality.CloseInspection(id, request, ct);
        return NoContent();
    }
}
