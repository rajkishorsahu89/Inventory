using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Purchasing.Application;
using ERP.Modules.Purchasing.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP.Api.Controllers.Purchasing;

// Authenticated supplier-portal actions — gated purely by the SupplierAuth JWT
// scheme, not by RequireModule/RequirePermission (a supplier has no RolePermissions
// row; the scheme boundary is what enforces isolation). Every action filters by
// ICurrentSupplierContext.SupplierId — no supplierId route param exists, so a
// caller can never ask for another supplier's data.
[ApiController]
[Route("api/supplier-portal")]
[Authorize(AuthenticationSchemes = "SupplierAuth")]
public class SupplierPortalController : ControllerBase
{
    private readonly PurchasingDbContext _db;
    private readonly ICurrentSupplierContext _currentSupplier;
    private readonly ITenantContext _tenant;

    public SupplierPortalController(PurchasingDbContext db, ICurrentSupplierContext currentSupplier, ITenantContext tenant)
    {
        _db = db;
        _currentSupplier = currentSupplier;
        _tenant = tenant;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var supplier = await _db.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == _currentSupplier.SupplierId)
            .Select(s => new { s.Id, s.Name, s.Email, s.Phone, s.ContactPerson, s.Address })
            .SingleOrDefaultAsync(cancellationToken);

        return supplier is null ? NotFound() : Ok(supplier);
    }

    [HttpGet("purchase-orders")]
    public async Task<IActionResult> GetPurchaseOrders(CancellationToken cancellationToken)
    {
        var pos = await _db.PurchaseOrders
            .Include(po => po.Lines)
            .AsNoTracking()
            .Where(po => po.SupplierId == _currentSupplier.SupplierId)
            .OrderByDescending(po => po.OrderDate)
            .ToListAsync(cancellationToken);

        var result = pos.Select(po => new
        {
            po.Id,
            po.PoNumber,
            po.Status,
            po.OrderDate,
            po.ExpectedDate,
            po.Notes,
            TotalAmount = po.Lines.Sum(l => l.OrderedQty * l.UnitPrice),
            Lines = po.Lines.Select(l => new
            {
                l.Id,
                l.ProductName,
                l.OrderedQty,
                l.ReceivedQty,
                l.UnitPrice,
            })
        });

        return Ok(result);
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(CancellationToken cancellationToken)
    {
        var supplierId = _currentSupplier.SupplierId;
        var supplierPOIds = await _db.PurchaseOrders
            .AsNoTracking()
            .Where(po => po.SupplierId == supplierId)
            .Select(po => po.Id)
            .ToListAsync(cancellationToken);

        var invoices = await _db.SupplierInvoices
            .AsNoTracking()
            .Where(i => supplierPOIds.Contains(i.PoId))
            .OrderByDescending(i => i.InvoiceDate)
            .Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                i.PoNumber,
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

    [HttpPost("invoices")]
    public async Task<IActionResult> SubmitInvoice([FromBody] SubmitInvoicePortalRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.InvoiceNumber)) return BadRequest("Invoice number is required.");
        if (request.TotalAmount <= 0) return BadRequest("Total amount must be greater than zero.");

        var supplierId = _currentSupplier.SupplierId;
        var supplier = await _db.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == supplierId)
            .Select(s => new { s.Name })
            .SingleOrDefaultAsync(cancellationToken);

        if (supplier is null) return Unauthorized();

        var po = await _db.PurchaseOrders
            .AsNoTracking()
            .Where(p => p.Id == request.PoId && p.SupplierId == supplierId)
            .Select(p => new { p.PoNumber })
            .SingleOrDefaultAsync(cancellationToken);

        if (po is null) return BadRequest("Purchase order not found or does not belong to you.");

        var invoice = SupplierInvoice.Create(
            _tenant.TenantId, request.PoId, po.PoNumber, supplierId, supplier.Name,
            request.InvoiceNumber.Trim(),
            request.InvoiceDate == default ? DateTime.UtcNow : request.InvoiceDate,
            request.DueDate,
            request.TotalAmount,
            request.Notes);

        _db.SupplierInvoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { invoice.Id });
    }
}

public record SubmitInvoicePortalRequest(Guid PoId, string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, string? Notes);
