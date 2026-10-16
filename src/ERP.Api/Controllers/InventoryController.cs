using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Inventory.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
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
    private readonly ICurrentUserContext _currentUser;
    private readonly INotificationService _notifications;

    public InventoryController(IInventoryService service, ITenantContext tenant, ICurrentUserContext currentUser, INotificationService notifications)
    {
        _service = service;
        _tenant = tenant;
        _currentUser = currentUser;
        _notifications = notifications;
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

        // Push low-stock notification if stock dropped at or below reorder level
        var product = await _service.GetById(id, ct);
        if (product is not null && product.CurrentStock <= product.ReorderLevel && request.MovementType != "In")
        {
            var level = product.CurrentStock == 0 ? "out of stock" : $"low ({product.CurrentStock} {product.Unit} left, reorder at {product.ReorderLevel})";
            _ = _notifications.Create(
                _tenant.TenantId,
                _currentUser.UserId,
                $"Stock alert: {product.Name}",
                $"{product.Name} is {level}.",
                "/inventory/products",
                NotificationCategory.LowStock,
                ct);
        }

        return NoContent();
    }

    [HttpGet("products/{id:guid}/movements")]
    public async Task<IActionResult> GetMovements(Guid id, CancellationToken ct)
        => Ok(await _service.GetMovements(id, ct));

    [HttpPost("products/import")]
    public async Task<IActionResult> ImportProducts([FromBody] List<BulkImportProductRequest> items, CancellationToken ct)
    {
        var result = await _service.BulkImport(_tenant.TenantId, items, ct);
        return Ok(result);
    }

    [HttpPost("products/batch-adjust")]
    public async Task<IActionResult> BatchAdjust([FromBody] List<BatchAdjustItem> items, CancellationToken ct)
    {
        foreach (var item in items)
        {
            try
            {
                await _service.AdjustStock(item.ProductId, new AdjustStockRequest(item.MovementType, item.Quantity, item.Note), ct);
                var product = await _service.GetById(item.ProductId, ct);
                if (product is not null && product.CurrentStock <= product.ReorderLevel && item.MovementType != "In")
                {
                    var level = product.CurrentStock == 0 ? "out of stock" : $"low ({product.CurrentStock} {product.Unit} left, reorder at {product.ReorderLevel})";
                    _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                        $"Stock alert: {product.Name}", $"{product.Name} is {level}.",
                        "/inventory/products", NotificationCategory.LowStock, ct);
                }
            }
            catch { /* skip products that can't be adjusted */ }
        }
        return NoContent();
    }

    [HttpDelete("products/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.Delete(id, ct);
        return NoContent();
    }

    // Stock transfers
    [HttpGet("transfers")]
    public async Task<IActionResult> GetTransfers(CancellationToken ct) => Ok(await _service.GetTransfers(ct));

    [HttpPost("transfers")]
    public async Task<IActionResult> CreateTransfer([FromBody] CreateStockTransferRequest request, CancellationToken ct)
        => Ok(new { id = await _service.CreateTransfer(_tenant.TenantId, request, ct) });

    [HttpPost("transfers/{id:guid}/complete")]
    public async Task<IActionResult> CompleteTransfer(Guid id, CancellationToken ct)
    {
        var transfers = await _service.GetTransfers(ct);
        var t = transfers.FirstOrDefault(x => x.Id == id);
        await _service.CompleteTransfer(id, ct);
        if (t is not null)
            _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                $"Stock transfer completed",
                $"{t.Qty} × {t.ProductName} moved from {t.FromLocation} to {t.ToLocation}.",
                "/inventory/transfers", NotificationCategory.StockTransferCompleted, ct);
        return NoContent();
    }

    [HttpPost("transfers/{id:guid}/cancel")]
    public async Task<IActionResult> CancelTransfer(Guid id, CancellationToken ct)
    { await _service.CancelTransfer(id, ct); return NoContent(); }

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

    // Supplier products
    [HttpGet("supplier-products")]
    public async Task<IActionResult> GetSupplierProducts(CancellationToken ct)
        => Ok(await _service.GetSupplierProducts(ct));

    [HttpPost("supplier-products")]
    public async Task<IActionResult> CreateSupplierProduct([FromBody] CreateSupplierProductRequest request, CancellationToken ct)
    {
        var id = await _service.CreateSupplierProduct(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("supplier-products/{id:guid}")]
    public async Task<IActionResult> UpdateSupplierProduct(Guid id, [FromBody] UpdateSupplierProductRequest request, CancellationToken ct)
    {
        await _service.UpdateSupplierProduct(id, request, ct);
        return NoContent();
    }

    [HttpDelete("supplier-products/{id:guid}")]
    public async Task<IActionResult> DeleteSupplierProduct(Guid id, CancellationToken ct)
    {
        await _service.DeleteSupplierProduct(id, ct);
        return NoContent();
    }

    [HttpPost("supplier-products/{id:guid}/set-preferred")]
    public async Task<IActionResult> SetPreferredSupplier(Guid id, CancellationToken ct)
    {
        await _service.SetPreferredSupplier(id, ct);
        return NoContent();
    }
}
