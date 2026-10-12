using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Inventory.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
[RequireModule("INVENTORY")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _service;
    private readonly ITenantContext _tenant;

    public InventoryController(IInventoryService service, ITenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _service.GetAll(ct));

    [HttpGet("products/{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var product = await _service.GetById(id, ct);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost("products")]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken ct)
    {
        var id = await _service.Create(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("products/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest request, CancellationToken ct)
    {
        await _service.Update(id, request, ct);
        return NoContent();
    }

    [HttpPost("products/{id:guid}/stock")]
    public async Task<IActionResult> AdjustStock(Guid id, [FromBody] AdjustStockRequest request, CancellationToken ct)
    {
        await _service.AdjustStock(id, request, ct);
        return NoContent();
    }

    [HttpGet("products/{id:guid}/movements")]
    public async Task<IActionResult> GetMovements(Guid id, CancellationToken ct)
        => Ok(await _service.GetMovements(id, ct));

    [HttpDelete("products/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.Delete(id, ct);
        return NoContent();
    }

    // Category master
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
        => Ok(await _service.GetCategories(ct));

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        var id = await _service.CreateCategory(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("categories/{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        await _service.UpdateCategory(id, request, ct);
        return NoContent();
    }

    [HttpPost("categories/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleCategoryActive(Guid id, CancellationToken ct)
    {
        await _service.ToggleCategoryActive(id, ct);
        return NoContent();
    }

    [HttpDelete("categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        await _service.DeleteCategory(id, ct);
        return NoContent();
    }
}
