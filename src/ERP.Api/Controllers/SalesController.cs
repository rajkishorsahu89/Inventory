using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Inventory.Application;
using ERP.Modules.Sales.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize]
[RequireModule("SALES")]
public class SalesController : ControllerBase
{
    private readonly ISalesService _sales;
    private readonly IInventoryService _inventory;
    private readonly ITenantContext _tenant;

    public SalesController(ISalesService sales, IInventoryService inventory, ITenantContext tenant)
    {
        _sales = sales; _inventory = inventory; _tenant = tenant;
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken ct) => Ok(await _sales.GetOrders(ct));

    [HttpGet("orders/{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await _sales.GetOrder(id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder([FromBody] CreateSalesOrderRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateOrder(_tenant.TenantId, request, ct) });

    [HttpPost("orders/{id:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        await _sales.ConfirmOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/fulfill")]
    public async Task<IActionResult> Fulfill(Guid id, CancellationToken ct)
    {
        var order = await _sales.GetOrder(id, ct);
        if (order is null) return NotFound();

        // Create stock-out movement for each line
        foreach (var line in order.Lines)
        {
            try
            {
                await _inventory.AdjustStock(line.ProductId, new AdjustStockRequest("Out", line.Qty, $"Fulfilled via {order.SoNumber}"), ct);
            }
            catch { /* product may not exist in inventory — skip */ }
        }

        await _sales.FulfillOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _sales.CancelOrder(id, ct);
        return NoContent();
    }

    // Customer master
    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(CancellationToken ct) => Ok(await _sales.GetCustomers(ct));

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateCustomer(_tenant.TenantId, request, ct) });

    [HttpPut("customers/{id:guid}")]
    public async Task<IActionResult> UpdateCustomer(Guid id, [FromBody] UpdateCustomerRequest request, CancellationToken ct)
    {
        await _sales.UpdateCustomer(id, request, ct);
        return NoContent();
    }

    [HttpDelete("customers/{id:guid}")]
    public async Task<IActionResult> DeleteCustomer(Guid id, CancellationToken ct)
    {
        await _sales.DeleteCustomer(id, ct);
        return NoContent();
    }
}
