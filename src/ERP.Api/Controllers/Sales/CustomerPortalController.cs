using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Sales.Application;
using ERP.Modules.Sales.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers.Sales;

// Authenticated customer-portal actions — gated purely by the CustomerAuth JWT
// scheme, not by RequireModule/RequirePermission (a customer has no RolePermissions
// row; the scheme boundary is what enforces isolation). Every action filters data
// by the customer's email, which is how sales entities reference customers.
[ApiController]
[Route("api/customer-portal")]
[Authorize(AuthenticationSchemes = "CustomerAuth")]
public class CustomerPortalController : ControllerBase
{
    private readonly SalesDbContext _db;
    private readonly ICurrentCustomerContext _currentCustomer;
    private readonly ITenantContext _tenant;
    private readonly ISalesService _sales;

    public CustomerPortalController(SalesDbContext db, ICurrentCustomerContext currentCustomer, ITenantContext tenant, ISalesService sales)
    {
        _db = db;
        _currentCustomer = currentCustomer;
        _tenant = tenant;
        _sales = sales;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .Where(c => c.Id == _currentCustomer.CustomerId)
            .Select(c => new { c.Id, c.Name, c.Email, c.Phone, c.ContactPerson, c.Address, c.IsActive })
            .SingleOrDefaultAsync(cancellationToken);

        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .Where(c => c.Id == _currentCustomer.CustomerId)
            .Select(c => new { c.Email })
            .SingleOrDefaultAsync(cancellationToken);

        if (customer?.Email is null) return Ok(Array.Empty<object>());

        var orders = await _db.SalesOrders
            .Include(o => o.Lines)
            .AsNoTracking()
            .Where(o => o.CustomerEmail == customer.Email)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);

        var result = orders.Select(o => new
        {
            o.Id,
            o.SoNumber,
            o.Status,
            o.OrderDate,
            o.Notes,
            TotalAmount = o.Lines.Sum(l => l.Qty * l.UnitPrice),
            Lines = o.Lines.Select(l => new
            {
                l.Id,
                l.ProductName,
                l.Qty,
                l.UnitPrice,
                LineTotal = l.Qty * l.UnitPrice,
            })
        });

        return Ok(result);
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .Where(c => c.Id == _currentCustomer.CustomerId)
            .Select(c => new { c.Email })
            .SingleOrDefaultAsync(cancellationToken);

        if (customer?.Email is null) return Ok(Array.Empty<object>());

        var invoices = await _db.CustomerInvoices
            .AsNoTracking()
            .Where(i => i.CustomerEmail == customer.Email)
            .OrderByDescending(i => i.InvoiceDate)
            .Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                i.SoNumber,
                i.InvoiceDate,
                i.DueDate,
                i.TotalAmount,
                i.AmountPaid,
                i.Status,
                Outstanding = i.TotalAmount - i.AmountPaid
            })
            .ToListAsync(cancellationToken);

        return Ok(invoices);
    }

    [HttpPost("tickets")]
    public async Task<IActionResult> RaiseTicket([FromBody] RaiseTicketPortalRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Subject)) return BadRequest("Subject is required.");
        if (string.IsNullOrWhiteSpace(request.Description)) return BadRequest("Description is required.");

        var customer = await _db.Customers
            .AsNoTracking()
            .Where(c => c.Id == _currentCustomer.CustomerId)
            .Select(c => new { c.Name })
            .SingleOrDefaultAsync(cancellationToken);

        if (customer is null) return Unauthorized();

        var priority = request.Priority ?? "Medium";
        var id = await _sales.CreateTicket(_tenant.TenantId,
            new CreateTicketRequest(customer.Name, request.Subject.Trim(), request.Description.Trim(), priority),
            cancellationToken);

        return Ok(new { id });
    }
}

public record RaiseTicketPortalRequest(string Subject, string Description, string? Priority);
