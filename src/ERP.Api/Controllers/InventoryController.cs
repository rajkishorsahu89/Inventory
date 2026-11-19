using System.Text.RegularExpressions;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Inventory.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize]
[RequireModule("INVENTORY")]
[RequirePermission("Inventory.View")]
public class InventoryController : ControllerBase
{
    private static readonly HashSet<string> AllowedImageMime = new(StringComparer.OrdinalIgnoreCase)
        { "image/jpeg", "image/png", "image/webp", "image/gif", "video/mp4", "video/quicktime" };

    private readonly IInventoryService _service;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserContext _currentUser;
    private readonly INotificationService _notifications;
    private readonly IUserService _users;
    private readonly IWebHostEnvironment _env;

    public InventoryController(IInventoryService service, ITenantContext tenant, ICurrentUserContext currentUser, INotificationService notifications, IUserService users, IWebHostEnvironment env)
    {
        _service = service;
        _tenant = tenant;
        _currentUser = currentUser;
        _notifications = notifications;
        _users = users;
        _env = env;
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

    [HttpPost("products/{id:guid}/image")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> UploadProductImage(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });
        if (!AllowedImageMime.Contains(file.ContentType))
            return BadRequest(new { error = "Only images (JPEG, PNG, WebP, GIF) and videos (MP4) are allowed." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"product-{id}{ext}";
        var dir = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, fileName);
        await using var stream = System.IO.File.Create(filePath);
        await file.CopyToAsync(stream, ct);

        var url = $"/uploads/products/{fileName}";
        await _service.SetImageUrl(id, url, ct);
        return Ok(new { url });
    }

    [HttpGet("reorder-suggestions")]
    public async Task<IActionResult> GetReorderSuggestions(CancellationToken ct)
    {
        var products = await _service.GetAll(ct);
        var suggestions = products
            .Where(p => p.IsActive && p.CurrentStock <= p.ReorderLevel)
            .Select(p => new
            {
                p.Id, p.Name, p.Sku, p.Category, p.Unit,
                p.CurrentStock, p.ReorderLevel,
                suggestedOrderQty = Math.Max(p.ReorderLevel * 2 - p.CurrentStock, p.ReorderLevel),
                urgency = p.CurrentStock <= 0 ? "OutOfStock" : p.CurrentStock <= p.ReorderLevel / 2 ? "Critical" : "Low",
            })
            .OrderByDescending(p => p.urgency == "OutOfStock").ThenByDescending(p => p.urgency == "Critical")
            .ToList();
        return Ok(suggestions);
    }

    [HttpDelete("products/{id:guid}/image")]
    public async Task<IActionResult> DeleteProductImage(Guid id, CancellationToken ct)
    {
        var product = await _service.GetById(id, ct);
        if (product?.ImageUrl is not null)
        {
            var filePath = Path.Combine(_env.WebRootPath, product.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }
        await _service.SetImageUrl(id, null, ct);
        return NoContent();
    }

    [HttpGet("movements")]
    public async Task<IActionResult> GetAllMovements([FromQuery] int take, CancellationToken ct)
        => Ok(await _service.GetAllMovements(take, ct));

    [HttpPost("movements")]
    public async Task<IActionResult> AddMovement([FromBody] AddMovementRequest request, CancellationToken ct)
    {
        var req = request with { CreatedBy = _currentUser.DisplayName };
        var dto = await _service.AddMovement(_tenant.TenantId, req, ct);
        return Ok(dto);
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

    // Stock adjustment batches (approval workflow)
    [HttpPost("adjustment-batches")]
    public async Task<IActionResult> SubmitAdjustmentBatch([FromBody] CreateAdjustmentBatchRequest request, CancellationToken ct)
    {
        var id = await _service.SubmitAdjustmentBatch(_tenant.TenantId, _currentUser.DisplayName, _currentUser.UserId, request, ct);

        if (request.NotifyApprovers is { Length: > 0 })
        {
            var emailRegex = new Regex(@"<(.+?)>");
            var actions = new[]
            {
                new NotificationAction("Approve", "primary", $"/api/inventory/adjustment-batches/{id}/approve"),
                new NotificationAction("Reject", "danger", null, "/inventory/adj-approvals"),
            };
            foreach (var approverStr in request.NotifyApprovers)
            {
                var match = emailRegex.Match(approverStr);
                var email = match.Success ? match.Groups[1].Value : approverStr;
                var user = await _users.FindByEmail(email.Trim(), ct);
                if (user is null) continue;
                await _notifications.Create(
                    _tenant.TenantId, user.Id,
                    "Stock Adjustment Approval Required",
                    $"{_currentUser.DisplayName} submitted {request.Lines.Count} adjustment line(s) for your approval.",
                    $"/inventory/adj-approvals?batch={id}",
                    NotificationCategory.StockAdjustmentApprovalRequested,
                    ct, actions);
            }
        }

        return Ok(new { id });
    }

    [HttpGet("adjustment-batches")]
    public async Task<IActionResult> GetAdjustmentBatches(CancellationToken ct)
        => Ok(await _service.GetAdjustmentBatches(ct));

    [HttpGet("adjustment-batches/statuses")]
    public async Task<IActionResult> GetBatchStatuses([FromQuery] string ids, CancellationToken ct)
    {
        var guids = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Where(s => Guid.TryParse(s, out _)).Select(Guid.Parse).ToArray();
        if (guids.Length == 0) return Ok(new Dictionary<string, string>());
        var statuses = await _service.GetBatchStatuses(guids, ct);
        return Ok(statuses.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value));
    }

    [HttpPost("adjustment-batches/{id:guid}/approve")]
    [RequirePermission("Inventory.Manage")]
    public async Task<IActionResult> ApproveAdjustmentBatch(Guid id, CancellationToken ct)
    {
        // Gap 3: enforce designated-approver gate
        var batch = await _service.GetAdjustmentBatchById(id, ct);
        if (batch is null) return NotFound();
        var approvers = batch.DesignatedApprovers;
        if (approvers.Length > 0)
        {
            var caller = await _users.GetById(_currentUser.UserId, ct);
            var callerEmail = caller?.Email?.ToLowerInvariant() ?? "";
            if (!approvers.Any(a => a.ToLowerInvariant().Contains(callerEmail)))
                return Forbid();
        }

        await _service.ApproveAdjustmentBatch(id, _currentUser.DisplayName, ct);
        await _notifications.ClearActionsByUrlFragment($"/adjustment-batches/{id}/", ct);

        // Gap 1: notify submitter
        if (batch.SubmittedByUserId.HasValue)
            await _notifications.Create(
                _tenant.TenantId, batch.SubmittedByUserId.Value,
                $"Batch {batch.BatchRef} Approved",
                $"{_currentUser.DisplayName} approved your stock adjustment batch.",
                "/inventory/adj-approvals",
                NotificationCategory.StockAdjustmentApprovalRequested, ct);

        return NoContent();
    }

    [HttpPost("adjustment-batches/{id:guid}/reject")]
    [RequirePermission("Inventory.Manage")]
    public async Task<IActionResult> RejectAdjustmentBatch(Guid id, [FromBody] RejectAdjustmentBatchRequest request, CancellationToken ct)
    {
        // Gap 3: enforce designated-approver gate
        var batch = await _service.GetAdjustmentBatchById(id, ct);
        if (batch is null) return NotFound();
        var approvers = batch.DesignatedApprovers;
        if (approvers.Length > 0)
        {
            var caller = await _users.GetById(_currentUser.UserId, ct);
            var callerEmail = caller?.Email?.ToLowerInvariant() ?? "";
            if (!approvers.Any(a => a.ToLowerInvariant().Contains(callerEmail)))
                return Forbid();
        }

        await _service.RejectAdjustmentBatch(id, request.Reason, ct);
        await _notifications.ClearActionsByUrlFragment($"/adjustment-batches/{id}/", ct);

        // Gap 1: notify submitter
        if (batch.SubmittedByUserId.HasValue)
            await _notifications.Create(
                _tenant.TenantId, batch.SubmittedByUserId.Value,
                $"Batch {batch.BatchRef} Rejected",
                $"{_currentUser.DisplayName} rejected your batch. Reason: {request.Reason}",
                "/inventory/adj-approvals",
                NotificationCategory.StockAdjustmentApprovalRequested, ct);

        return NoContent();
    }

    [HttpPut("adjustment-batches/{id:guid}/approvers")]
    public async Task<IActionResult> ReassignApprovers(Guid id, [FromBody] ReassignApproversRequest request, CancellationToken ct)
    {
        var updated = await _service.ReassignApprovers(id, request.Approvers, ct);

        // Gap 2: clear old approver notifications before sending new ones
        await _notifications.ClearActionsByUrlFragment($"/adjustment-batches/{id}/", ct);

        if (request.Approvers is { Length: > 0 })
        {
            var emailRegex = new Regex(@"<(.+?)>");
            var actions = new[]
            {
                new NotificationAction("Approve", "primary", $"/api/inventory/adjustment-batches/{id}/approve"),
                new NotificationAction("Reject", "danger", null, "/inventory/adj-approvals"),
            };
            foreach (var approverStr in request.Approvers)
            {
                var match = emailRegex.Match(approverStr);
                var email = match.Success ? match.Groups[1].Value : approverStr;
                var user = await _users.FindByEmail(email.Trim(), ct);
                if (user is null) continue;
                await _notifications.Create(
                    _tenant.TenantId, user.Id,
                    "Stock Adjustment Approval Reassigned to You",
                    $"{_currentUser.DisplayName} assigned a pending adjustment batch for your approval.",
                    $"/inventory/adj-approvals?batch={id}",
                    NotificationCategory.StockAdjustmentApprovalRequested,
                    ct, actions);
            }
        }

        return Ok(new { approvers = updated });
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
        {
            var summary = t.Lines is { Count: > 0 }
                ? $"{t.Lines.Count} product(s)"
                : $"{t.Qty} × {t.ProductName}";
            _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                "Stock transfer completed",
                $"{summary} moved from {t.FromLocation} to {t.ToLocation}.",
                "/inventory/transfers", NotificationCategory.StockTransferCompleted, ct);
        }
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

    // Product image gallery
    [HttpGet("products/{id:guid}/images")]
    public async Task<IActionResult> GetProductImages(Guid id, CancellationToken ct)
        => Ok(await _service.GetProductImages(id, ct));

    [HttpPost("products/{id:guid}/images")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> AddProductImage(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });
        if (!AllowedImageMime.Contains(file.ContentType))
            return BadRequest(new { error = "Only images (JPEG, PNG, WebP, GIF) are allowed." });

        var existing = await _service.GetProductImages(id, ct);
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"product-{id}-{Guid.NewGuid():N}{ext}";
        var dir = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, fileName);
        await using var stream = System.IO.File.Create(filePath);
        await file.CopyToAsync(stream, ct);

        var url = $"/uploads/products/{fileName}";
        var imageId = await _service.AddProductImage(id, url, ct);
        return Ok(new { id = imageId, url });
    }

    [HttpDelete("products/{id:guid}/images/{imageId:guid}")]
    public async Task<IActionResult> DeleteProductImageById(Guid id, Guid imageId, CancellationToken ct)
    {
        var images = await _service.GetProductImages(id, ct);
        var img = images.FirstOrDefault(i => i.Id == imageId);
        if (img is not null)
        {
            var filePath = Path.Combine(_env.WebRootPath, img.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }
        await _service.DeleteProductImageById(imageId, ct);
        return NoContent();
    }

    [HttpPost("products/{id:guid}/images/{imageId:guid}/set-primary")]
    public async Task<IActionResult> SetPrimaryProductImage(Guid id, Guid imageId, CancellationToken ct)
    {
        await _service.SetPrimaryProductImage(imageId, id, ct);
        return NoContent();
    }

    // Warehouses
    [HttpGet("warehouses")]
    public async Task<IActionResult> GetWarehouses(CancellationToken ct) => Ok(await _service.GetWarehouses(ct));

    [HttpPost("warehouses")]
    public async Task<IActionResult> CreateWarehouse([FromBody] CreateWarehouseRequest request, CancellationToken ct)
        => Ok(new { id = await _service.CreateWarehouse(_tenant.TenantId, request, ct) });

    [HttpPut("warehouses/{id:guid}")]
    public async Task<IActionResult> UpdateWarehouse(Guid id, [FromBody] UpdateWarehouseRequest request, CancellationToken ct)
    {
        await _service.UpdateWarehouse(id, request, ct);
        return NoContent();
    }

    [HttpDelete("warehouses/{id:guid}")]
    public async Task<IActionResult> DeleteWarehouse(Guid id, CancellationToken ct)
    {
        await _service.DeleteWarehouse(id, ct);
        return NoContent();
    }

    // Stock valuation
    [HttpGet("valuation")]
    public async Task<IActionResult> GetStockValuation(CancellationToken ct) => Ok(await _service.GetStockValuation(ct));

    // Serial / lot tracking
    [HttpGet("products/{id:guid}/lots")]
    public async Task<IActionResult> GetStockLots(Guid id, CancellationToken ct) => Ok(await _service.GetStockLots(id, ct));

    [HttpPost("lots")]
    public async Task<IActionResult> CreateStockLot([FromBody] CreateStockLotRequest request, CancellationToken ct)
        => Ok(new { id = await _service.CreateStockLot(_tenant.TenantId, request, ct) });

    [HttpPost("lots/{id:guid}/consume")]
    public async Task<IActionResult> ConsumeStockLot(Guid id, [FromBody] ConsumeStockLotRequest request, CancellationToken ct)
    {
        try
        {
            await _service.ConsumeStockLot(id, request.Qty, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Product variants
    [HttpGet("variant-groups")]
    public async Task<IActionResult> GetVariantGroups(CancellationToken ct) => Ok(await _service.GetVariantGroups(ct));

    [HttpGet("products/{id:guid}/variant-group")]
    public async Task<IActionResult> GetVariantGroupByProduct(Guid id, CancellationToken ct)
    {
        var g = await _service.GetVariantGroupByProduct(id, ct);
        return g is null ? NotFound() : Ok(g);
    }

    [HttpPost("variant-groups")]
    public async Task<IActionResult> CreateVariantGroup([FromBody] CreateVariantGroupRequest request, CancellationToken ct)
        => Ok(new { id = await _service.CreateVariantGroup(_tenant.TenantId, request, ct) });

    [HttpPut("variant-groups/{id:guid}/attributes")]
    public async Task<IActionResult> UpdateVariantGroupAttributes(Guid id, [FromBody] UpdateVariantAttributesRequest request, CancellationToken ct)
    {
        await _service.UpdateVariantGroupAttributes(id, request.AttributeNames, ct);
        return NoContent();
    }

    [HttpDelete("variant-groups/{id:guid}")]
    public async Task<IActionResult> DeleteVariantGroup(Guid id, CancellationToken ct)
    {
        await _service.DeleteVariantGroup(id, ct);
        return NoContent();
    }

    [HttpPost("variant-groups/{id:guid}/variants")]
    public async Task<IActionResult> AddVariant(Guid id, [FromBody] CreateProductVariantRequest request, CancellationToken ct)
        => Ok(new { id = await _service.AddVariant(_tenant.TenantId, id, request, ct) });

    [HttpPut("variants/{id:guid}")]
    public async Task<IActionResult> UpdateVariant(Guid id, [FromBody] UpdateProductVariantRequest request, CancellationToken ct)
    {
        await _service.UpdateVariant(id, request, ct);
        return NoContent();
    }

    [HttpDelete("variants/{id:guid}")]
    public async Task<IActionResult> DeleteVariant(Guid id, CancellationToken ct)
    {
        await _service.DeleteVariant(id, ct);
        return NoContent();
    }

    [HttpPost("variants/{id:guid}/adjust-stock")]
    public async Task<IActionResult> AdjustVariantStock(Guid id, [FromBody] AdjustStockRequest request, CancellationToken ct)
    {
        await _service.AdjustVariantStock(id, request, ct);
        return NoContent();
    }

    // Bin locations
    [HttpGet("warehouses/{warehouseId:guid}/bin-locations")]
    public async Task<IActionResult> GetBinLocations(Guid warehouseId, CancellationToken ct)
        => Ok(await _service.GetBinLocations(warehouseId, ct));

    [HttpPost("bin-locations")]
    public async Task<IActionResult> CreateBinLocation([FromBody] CreateBinLocationRequest request, CancellationToken ct)
        => Ok(new { id = await _service.CreateBinLocation(_tenant.TenantId, request, ct) });

    [HttpPut("bin-locations/{id:guid}")]
    public async Task<IActionResult> UpdateBinLocation(Guid id, [FromBody] UpdateBinLocationRequest request, CancellationToken ct)
    {
        await _service.UpdateBinLocation(id, request, ct);
        return NoContent();
    }

    [HttpDelete("bin-locations/{id:guid}")]
    public async Task<IActionResult> DeleteBinLocation(Guid id, CancellationToken ct)
    {
        await _service.DeleteBinLocation(id, ct);
        return NoContent();
    }

    // Product kitting
    [HttpGet("products/{id:guid}/kit-lines")]
    public async Task<IActionResult> GetKitLines(Guid id, CancellationToken ct)
    {
        var kit = await _service.GetKitLines(id, ct);
        return kit is null ? NotFound() : Ok(kit);
    }

    [HttpPut("products/{id:guid}/kit-lines")]
    public async Task<IActionResult> SetKitLines(Guid id, [FromBody] SetKitLinesRequest request, CancellationToken ct)
    {
        await _service.SetKitLines(_tenant.TenantId, id, request, ct);
        return NoContent();
    }

    // Stock aging report
    [HttpGet("reports/stock-aging")]
    public async Task<IActionResult> GetStockAgingReport(CancellationToken ct)
        => Ok(await _service.GetStockAgingReport(ct));
}

public record ConsumeStockLotRequest(int Qty);
public record UpdateVariantAttributesRequest(string[] AttributeNames);
