using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/assets")]
[Authorize]
public class AssetController : ControllerBase
{
    private readonly IAssetService _service;
    private readonly ITenantContext _tenant;

    public AssetController(IAssetService service, ITenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    [HttpGet]
    public async Task<IActionResult> GetAssets(CancellationToken ct)
        => Ok(await _service.GetAssets(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsset(Guid id, CancellationToken ct)
    {
        var asset = await _service.GetAsset(id, ct);
        return asset is null ? NotFound() : Ok(asset);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsset([FromBody] CreateAssetRequest request, CancellationToken ct)
    {
        var id = await _service.CreateAsset(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsset(Guid id, [FromBody] UpdateAssetRequest request, CancellationToken ct)
    {
        await _service.UpdateAsset(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/dispose")]
    public async Task<IActionResult> DisposeAsset(Guid id, CancellationToken ct)
    {
        await _service.DisposeAsset(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/depreciate")]
    public async Task<IActionResult> RecordDepreciation(Guid id, [FromBody] RecordDepreciationRequest request, CancellationToken ct)
    {
        await _service.RecordDepreciation(id, request, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/depreciations")]
    public async Task<IActionResult> GetDepreciations(Guid id, CancellationToken ct)
        => Ok(await _service.GetDepreciations(id, ct));
}
