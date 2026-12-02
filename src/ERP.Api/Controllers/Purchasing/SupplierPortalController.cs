using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Purchasing.Application;
using ERP.Modules.Purchasing.Infrastructure.Persistence;
using ERP.Platform.Persistence;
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
    private readonly PlatformDbContext _platformDb;
    private readonly ICurrentSupplierContext _currentSupplier;
    private readonly ITenantContext _tenant;
    private readonly ISupplierDocumentStorage _documentStorage;

    public SupplierPortalController(PurchasingDbContext db, PlatformDbContext platformDb,
        ICurrentSupplierContext currentSupplier, ITenantContext tenant, ISupplierDocumentStorage documentStorage)
    {
        _db = db;
        _platformDb = platformDb;
        _currentSupplier = currentSupplier;
        _tenant = tenant;
        _documentStorage = documentStorage;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var supplier = await _db.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == _currentSupplier.SupplierId)
            .Select(s => new { s.Id, s.Name, s.Email, s.Phone, s.ContactPerson, s.Address })
            .SingleOrDefaultAsync(cancellationToken);

        if (supplier is null) return NotFound();

        var orgLogoUrl = await _platformDb.Organisations
            .AsNoTracking()
            .Where(o => o.Id == _tenant.TenantId)
            .Select(o => o.LogoUrl)
            .SingleOrDefaultAsync(cancellationToken);

        return Ok(new
        {
            supplier.Id, supplier.Name, supplier.Email, supplier.Phone,
            supplier.ContactPerson, supplier.Address,
            OrgLogoUrl = orgLogoUrl,
        });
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
            po.AcknowledgedAt,
            po.AcknowledgementNote,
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
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10_485_760)]
    public async Task<IActionResult> SubmitInvoice(
        [FromForm] Guid poId,
        [FromForm] string invoiceNumber,
        [FromForm] DateTime invoiceDate,
        [FromForm] DateTime? dueDate,
        [FromForm] decimal totalAmount,
        [FromForm] string? notes,
        IFormFile? attachment,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber)) return BadRequest("Invoice number is required.");
        if (totalAmount <= 0) return BadRequest("Total amount must be greater than zero.");

        var supplierId = _currentSupplier.SupplierId;
        var supplier = await _db.Suppliers
            .AsNoTracking()
            .Where(s => s.Id == supplierId)
            .Select(s => new { s.Name })
            .SingleOrDefaultAsync(cancellationToken);

        if (supplier is null) return Unauthorized();

        var po = await _db.PurchaseOrders
            .AsNoTracking()
            .Where(p => p.Id == poId && p.SupplierId == supplierId)
            .Select(p => new { p.PoNumber })
            .SingleOrDefaultAsync(cancellationToken);

        if (po is null) return BadRequest("Purchase order not found or does not belong to you.");

        var invoice = SupplierInvoice.Create(
            _tenant.TenantId, poId, po.PoNumber, supplierId, supplier.Name,
            invoiceNumber.Trim(),
            invoiceDate == default ? DateTime.UtcNow : invoiceDate,
            dueDate,
            totalAmount,
            notes);

        _db.SupplierInvoices.Add(invoice);

        if (attachment is { Length: > 0 })
        {
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".docx", ".xlsx" };
            var ext = Path.GetExtension(attachment.FileName);
            if (!allowed.Contains(ext)) return BadRequest("Attachment type not allowed.");
            var docId = Guid.NewGuid();
            var storageKey = await _documentStorage.Save(_tenant.TenantId, docId, ext, attachment.OpenReadStream(), cancellationToken);
            var doc = SupplierDocument.Create(_tenant.TenantId, supplierId, poId, "InvoiceAttachment", attachment.FileName, storageKey, $"Attachment for invoice {invoiceNumber}");
            _db.Set<SupplierDocument>().Add(doc);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { invoice.Id });
    }

    // Gap 1: PO acknowledgement from supplier
    [HttpPost("purchase-orders/{id:guid}/acknowledge")]
    public async Task<IActionResult> AcknowledgePurchaseOrder(Guid id,
        [FromBody] AcknowledgePoPortalRequest request, CancellationToken cancellationToken)
    {
        var po = await _db.PurchaseOrders
            .Where(p => p.Id == id && p.SupplierId == _currentSupplier.SupplierId)
            .FirstOrDefaultAsync(cancellationToken);

        if (po is null) return NotFound();

        po.Acknowledge(request.Note);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { po.Id, po.AcknowledgedAt, po.AcknowledgementNote });
    }

    // Gap 3: Delivery notification from supplier (creates GRN draft)
    [HttpPost("purchase-orders/{id:guid}/delivery-notification")]
    public async Task<IActionResult> SubmitDeliveryNotification(Guid id,
        [FromBody] DeliveryNotificationRequest request, CancellationToken cancellationToken)
    {
        var supplierId = _currentSupplier.SupplierId;
        var po = await _db.PurchaseOrders
            .Include(p => p.Lines)
            .Where(p => p.Id == id && p.SupplierId == supplierId)
            .FirstOrDefaultAsync(cancellationToken);

        if (po is null) return NotFound();
        if (po.Status is not ("Approved" or "PartiallyReceived"))
            return BadRequest("Purchase order is not in a state that accepts delivery notifications.");

        var supplier = await _db.Suppliers.AsNoTracking()
            .Where(s => s.Id == supplierId)
            .Select(s => new { s.Name })
            .SingleAsync(cancellationToken);

        var grnCount = await _db.GoodsReceiptNotes
            .CountAsync(g => g.PurchaseOrderId == id, cancellationToken);
        var grnNumber = $"GRN-SUPP-{po.PoNumber}-{grnCount + 1:00}";

        var grn = GoodsReceiptNote.Create(_tenant.TenantId, grnNumber, po.Id, po.PoNumber,
            supplierId, supplier.Name, request.DeliveredDate, request.Notes);

        foreach (var line in request.Lines)
        {
            var poLine = po.Lines.FirstOrDefault(l => l.Id == line.PoLineId);
            if (poLine is null) continue;
            grn.AddLine(_tenant.TenantId, poLine.Id, poLine.ProductId, poLine.ProductName,
                line.DeliveredQty, poLine.UnitPrice);
        }

        _db.GoodsReceiptNotes.Add(grn);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { grn.Id, grn.GrnNumber });
    }

    // Gap 4: Document upload (quality certificates, test reports)
    [HttpGet("documents")]
    public async Task<IActionResult> GetDocuments(CancellationToken cancellationToken)
    {
        var docs = await _db.SupplierDocuments
            .AsNoTracking()
            .Where(d => d.SupplierId == _currentSupplier.SupplierId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new
            {
                d.Id, d.DocumentType, d.FileName, d.Description, d.PoId, d.UploadedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(docs);
    }

    [HttpPost("documents")]
    [RequestSizeLimit(10_485_760)] // 10 MB
    public async Task<IActionResult> UploadDocument(
        [FromForm] string documentType,
        [FromForm] string? description,
        [FromForm] Guid? poId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "QualityCertificate", "TestReport", "PackingList", "Other" };
        if (!allowed.Contains(documentType))
            return BadRequest("Invalid document type.");

        var allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".pdf", ".jpg", ".jpeg", ".png", ".docx", ".xlsx" };
        var ext = Path.GetExtension(file.FileName);
        if (!allowedExtensions.Contains(ext))
            return BadRequest("File type not allowed.");

        var supplierId = _currentSupplier.SupplierId;

        if (poId.HasValue)
        {
            var poExists = await _db.PurchaseOrders.AsNoTracking()
                .AnyAsync(p => p.Id == poId.Value && p.SupplierId == supplierId, cancellationToken);
            if (!poExists) return BadRequest("Purchase order not found or does not belong to you.");
        }

        var documentId = Guid.NewGuid();
        await using var stream = file.OpenReadStream();
        var storageKey = await _documentStorage.Save(_tenant.TenantId, documentId, ext, stream, cancellationToken);

        var doc = SupplierDocument.Create(_tenant.TenantId, supplierId, poId,
            documentType, file.FileName, storageKey, description);

        _db.SupplierDocuments.Add(doc);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { doc.Id, doc.FileName, doc.DocumentType, doc.UploadedAt });
    }

    // Gap 5: RFQ response / quote submission
    [HttpGet("rfqs")]
    public async Task<IActionResult> GetRfqs(CancellationToken cancellationToken)
    {
        var rfqs = await _db.PurchaseRfqs
            .Include(r => r.Lines)
            .AsNoTracking()
            .Where(r => r.SupplierId == _currentSupplier.SupplierId && r.Status == "Sent")
            .OrderByDescending(r => r.RfqDate)
            .ToListAsync(cancellationToken);

        var result = rfqs.Select(r => new
        {
            r.Id, r.RfqNumber, r.Status, r.RfqDate, r.ExpiryDate, r.Notes,
            Lines = r.Lines.Select(l => new
            {
                l.Id, l.ProductName, l.Qty, l.UnitPrice
            })
        });

        return Ok(result);
    }

    [HttpPost("rfqs/{id:guid}/respond")]
    public async Task<IActionResult> RespondToRfq(Guid id,
        [FromBody] RfqResponseRequest request, CancellationToken cancellationToken)
    {
        var rfq = await _db.PurchaseRfqs
            .Include(r => r.Lines)
            .Where(r => r.Id == id && r.SupplierId == _currentSupplier.SupplierId)
            .FirstOrDefaultAsync(cancellationToken);

        if (rfq is null) return NotFound();
        if (rfq.Status != "Sent") return BadRequest("RFQ is not in Sent status.");

        foreach (var line in request.Lines)
            rfq.RespondToLine(line.LineId, line.QuotedPrice);

        rfq.SubmitResponse(request.Notes);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { rfq.Id, rfq.Status, rfq.ResponseNotes });
    }
}

public record SubmitInvoicePortalRequest(Guid PoId, string InvoiceNumber, DateTime InvoiceDate, DateTime? DueDate, decimal TotalAmount, string? Notes);
public record AcknowledgePoPortalRequest(string? Note);
public record DeliveryNotificationLineRequest(Guid PoLineId, int DeliveredQty);
public record DeliveryNotificationRequest(DateTime? DeliveredDate, string? Notes, List<DeliveryNotificationLineRequest> Lines);
public record RfqLineResponseRequest(Guid LineId, decimal QuotedPrice);
public record RfqResponseRequest(string? Notes, List<RfqLineResponseRequest> Lines);
