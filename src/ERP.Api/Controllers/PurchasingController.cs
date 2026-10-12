using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Inventory.Application;
using ERP.Modules.Purchasing.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/purchasing")]
[Authorize]
[RequireModule("PURCHASING")]
public class PurchasingController : ControllerBase
{
    private readonly IPurchasingService _purchasing;
    private readonly IInventoryService _inventory;
    private readonly ITenantContext _tenant;

    public PurchasingController(IPurchasingService purchasing, IInventoryService inventory, ITenantContext tenant)
    {
        _purchasing = purchasing; _inventory = inventory; _tenant = tenant;
    }

    [HttpGet("suppliers")]
    public async Task<IActionResult> GetSuppliers(CancellationToken ct) => Ok(await _purchasing.GetSuppliers(ct));

    [HttpPost("suppliers")]
    public async Task<IActionResult> CreateSupplier([FromBody] CreateSupplierRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateSupplier(_tenant.TenantId, request, ct) });

    [HttpPut("suppliers/{id:guid}")]
    public async Task<IActionResult> UpdateSupplier(Guid id, [FromBody] UpdateSupplierRequest request, CancellationToken ct)
    {
        await _purchasing.UpdateSupplier(id, request, ct);
        return NoContent();
    }

    [HttpDelete("suppliers/{id:guid}")]
    public async Task<IActionResult> DeleteSupplier(Guid id, CancellationToken ct)
    {
        await _purchasing.DeleteSupplier(id, ct);
        return NoContent();
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken ct) => Ok(await _purchasing.GetOrders(ct));

    [HttpGet("orders/{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await _purchasing.GetOrder(id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder([FromBody] CreatePurchaseOrderRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateOrder(_tenant.TenantId, request, ct) });

    [HttpPost("orders/{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct)
    {
        await _purchasing.SubmitOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await _purchasing.ApproveOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/receive")]
    public async Task<IActionResult> Receive(Guid id, CancellationToken ct)
    {
        var order = await _purchasing.GetOrder(id, ct);
        if (order is null) return NotFound();

        // Create stock-in movement for each line
        foreach (var line in order.Lines)
        {
            try
            {
                await _inventory.AdjustStock(line.ProductId, new AdjustStockRequest("In", line.OrderedQty, $"Received via {order.PoNumber}"), ct);
            }
            catch { /* product may not exist in inventory — skip */ }
        }

        await _purchasing.ReceiveOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _purchasing.CancelOrder(id, ct);
        return NoContent();
    }

    // Supplier invoices (AP)
    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(CancellationToken ct) => Ok(await _purchasing.GetInvoices(ct));

    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> GetInvoice(Guid id, CancellationToken ct)
    {
        var inv = await _purchasing.GetInvoice(id, ct);
        return inv is null ? NotFound() : Ok(inv);
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateSupplierInvoiceRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateInvoice(_tenant.TenantId, request, ct) });

    [HttpPost("invoices/{id:guid}/pay")]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordPaymentRequest request, CancellationToken ct)
    {
        await _purchasing.RecordInvoicePayment(id, request, ct);
        return NoContent();
    }
}
