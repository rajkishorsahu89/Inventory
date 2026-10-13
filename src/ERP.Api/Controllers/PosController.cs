using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Inventory.Application;
using ERP.Modules.Pos.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/pos")]
[Authorize]
[RequireModule("POS")]
public class PosController : ControllerBase
{
    private readonly IPosService _pos;
    private readonly ITenantContext _tenant;
    private readonly IInventoryService _inventory;

    public PosController(IPosService pos, ITenantContext tenant, IInventoryService inventory)
    {
        _pos = pos;
        _tenant = tenant;
        _inventory = inventory;
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(CancellationToken ct)
    {
        var products = await _inventory.GetAll(ct);
        return Ok(products
            .Where(p => p.IsActive)
            .Select(p => new { p.Id, p.Name, sku = p.Sku, unitPrice = p.UnitPrice, currentStock = p.CurrentStock, p.Unit })
            .OrderBy(p => p.Name));
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken ct)
        => Ok(await _pos.GetDashboard(ct));

    [HttpGet("sales")]
    public async Task<IActionResult> GetSales([FromQuery] int? year, [FromQuery] int? month, CancellationToken ct)
        => Ok(await _pos.GetSales(year, month, ct));

    [HttpGet("sales/{id:guid}")]
    public async Task<IActionResult> GetSale(Guid id, CancellationToken ct)
    {
        var sale = await _pos.GetSale(id, ct);
        return sale is null ? NotFound() : Ok(sale);
    }

    [HttpPost("sales")]
    public async Task<IActionResult> CreateSale([FromBody] CreatePosSaleRequest request, CancellationToken ct)
        => Ok(new { id = await _pos.CreateSale(_tenant.TenantId, request, ct) });

    [HttpPost("sales/{id:guid}/void")]
    public async Task<IActionResult> VoidSale(Guid id, CancellationToken ct)
    {
        await _pos.VoidSale(id, ct);
        return NoContent();
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(CancellationToken ct)
        => Ok(await _pos.GetCustomers(ct));
}
