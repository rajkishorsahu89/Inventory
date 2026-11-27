using ERP.Modules.Purchasing.Application;
using ERP.Modules.Quality.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchasing.Infrastructure.Persistence;

public class PurchasingService : IPurchasingService
{
    private readonly PurchasingDbContext _db;
    private readonly ISupplierInvoiceAttachmentStorage _attachmentStorage;
    private readonly IQualityService _quality;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly Dictionary<string, string> MimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".pdf", "application/pdf" },
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".png", "image/png" },
        { ".webp", "image/webp" },
    };

    public PurchasingService(PurchasingDbContext db, ISupplierInvoiceAttachmentStorage attachmentStorage, IQualityService quality)
    {
        _db = db;
        _attachmentStorage = attachmentStorage;
        _quality = quality;
    }

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliers(CancellationToken ct)
    {
        var rows = await _db.Suppliers.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync(ct);
        return rows.Select(s => new SupplierDto(s.Id, s.Name, s.Email, s.Phone, s.ContactPerson, s.Address, s.AverageRating, s.RatingCount)).ToList();
    }

    public async Task<Guid> CreateSupplier(Guid tenantId, CreateSupplierRequest request, CancellationToken ct)
    {
        var s = Supplier.Create(tenantId, request.Name, request.Email, request.Phone, request.ContactPerson, request.Address);
        _db.Suppliers.Add(s);
        await _db.SaveChangesAsync(ct);
        return s.Id;
    }

    public async Task UpdateSupplier(Guid id, UpdateSupplierRequest request, CancellationToken ct)
    {
        var s = await _db.Suppliers.FindAsync([id], ct) ?? throw new InvalidOperationException("Supplier not found.");
        s.Update(request.Name, request.Email, request.Phone, request.ContactPerson, request.Address);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteSupplier(Guid id, CancellationToken ct)
    {
        var s = await _db.Suppliers.FindAsync([id], ct);
        if (s is null) return;
        _db.Suppliers.Remove(s);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PurchaseOrderDto>> GetOrders(CancellationToken ct)
    {
        var rows = await _db.PurchaseOrders.AsNoTracking().Include(p => p.Lines)
            .OrderByDescending(p => p.OrderDate).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<PurchaseOrderDto?> GetOrder(Guid id, CancellationToken ct)
    {
        var p = await _db.PurchaseOrders.AsNoTracking().Include(p => p.Lines)
            .SingleOrDefaultAsync(p => p.Id == id, ct);
        return p is null ? null : ToDto(p);
    }

    public async Task<Guid> CreateOrder(Guid tenantId, CreatePurchaseOrderRequest request, CancellationToken ct)
    {
        var seq = (await _db.PurchaseOrders.CountAsync(ct)) + 1;
        var poNumber = $"PO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var order = PurchaseOrder.Create(tenantId, poNumber, request.SupplierId, request.SupplierName, request.ExpectedDate, request.Notes, request.Currency, request.ExchangeRate);
        foreach (var l in request.Lines)
            order.AddLine(l.ProductId, l.ProductName, l.OrderedQty, l.UnitPrice, l.TaxRatePercent);
        _db.PurchaseOrders.Add(order);
        await _db.SaveChangesAsync(ct);
        return order.Id;
    }

    public async Task SubmitOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.PurchaseOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Submit();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ApproveOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.PurchaseOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Approve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReceiveOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.PurchaseOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Receive();
        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.PurchaseOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    private static PurchaseOrderDto ToDto(PurchaseOrder p)
        => new(p.Id, p.PoNumber, p.SupplierId, p.SupplierName, p.Status, p.OrderDate, p.ExpectedDate, p.Notes,
            p.Lines.Select(l => new PurchaseOrderLineDto(l.Id, l.ProductId, l.ProductName, l.OrderedQty, l.ReceivedQty, l.UnitPrice, l.TaxRatePercent)).ToList(),
            p.Currency, p.ExchangeRate);

    // RFQs
    public async Task<IReadOnlyList<PurchaseRfqDto>> GetRfqs(CancellationToken ct)
    {
        var rows = await _db.PurchaseRfqs.AsNoTracking().Include(r => r.Lines)
            .OrderByDescending(r => r.RfqDate).ToListAsync(ct);
        return rows.Select(ToRfqDto).ToList();
    }

    public async Task<PurchaseRfqDto?> GetRfq(Guid id, CancellationToken ct)
    {
        var r = await _db.PurchaseRfqs.AsNoTracking().Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == id, ct);
        return r is null ? null : ToRfqDto(r);
    }

    public async Task<Guid> CreateRfq(Guid tenantId, CreateRfqRequest request, CancellationToken ct)
    {
        var seq = (await _db.PurchaseRfqs.CountAsync(ct)) + 1;
        var rfqNumber = $"RFQ-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var rfq = PurchaseRfq.Create(tenantId, rfqNumber, request.SupplierId, request.SupplierName, request.ExpiryDate, request.Notes);
        foreach (var l in request.Lines) rfq.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice);
        _db.PurchaseRfqs.Add(rfq);
        await _db.SaveChangesAsync(ct);
        return rfq.Id;
    }

    public async Task SendRfq(Guid id, CancellationToken ct)
    {
        var r = await _db.PurchaseRfqs.FindAsync([id], ct) ?? throw new InvalidOperationException("RFQ not found.");
        r.Send(); await _db.SaveChangesAsync(ct);
    }

    public async Task MarkRfqReceived(Guid id, CancellationToken ct)
    {
        var r = await _db.PurchaseRfqs.FindAsync([id], ct) ?? throw new InvalidOperationException("RFQ not found.");
        r.MarkReceived(); await _db.SaveChangesAsync(ct);
    }

    public async Task<Guid> ConvertRfqToOrder(Guid id, CancellationToken ct)
    {
        var rfq = await _db.PurchaseRfqs.Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new InvalidOperationException("RFQ not found.");
        var seq = (await _db.PurchaseOrders.CountAsync(ct)) + 1;
        var poNumber = $"PO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var order = PurchaseOrder.Create(rfq.TenantId, poNumber, rfq.SupplierId, rfq.SupplierName, rfq.ExpiryDate, rfq.Notes);
        foreach (var l in rfq.Lines) order.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice ?? 0);
        _db.PurchaseOrders.Add(order);
        rfq.MarkConverted();
        await _db.SaveChangesAsync(ct);
        return order.Id;
    }

    public async Task CancelRfq(Guid id, CancellationToken ct)
    {
        var r = await _db.PurchaseRfqs.FindAsync([id], ct) ?? throw new InvalidOperationException("RFQ not found.");
        r.Cancel(); await _db.SaveChangesAsync(ct);
    }

    private static PurchaseRfqDto ToRfqDto(PurchaseRfq r)
        => new(r.Id, r.RfqNumber, r.SupplierId, r.SupplierName, r.RfqDate, r.ExpiryDate, r.Status, r.Notes,
            r.Lines.Select(l => new PurchaseRfqLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.UnitPrice)).ToList());

    // Supplier invoices (AP)
    public async Task<IReadOnlyList<SupplierInvoiceDto>> GetInvoices(CancellationToken ct)
    {
        var rows = await _db.SupplierInvoices.AsNoTracking()
            .OrderByDescending(i => i.InvoiceDate).ToListAsync(ct);
        var orders = await _db.PurchaseOrders.AsNoTracking().Select(p => new { p.Id, p.PoNumber }).ToListAsync(ct);
        var poMap = orders.ToDictionary(p => p.Id, p => p.PoNumber);
        var poIds = rows.Select(r => r.PoId).Distinct().ToList();
        var linesByPo = await _db.PurchaseOrderLines.AsNoTracking()
            .Where(l => poIds.Contains(l.PurchaseOrderId))
            .GroupBy(l => l.PurchaseOrderId)
            .ToDictionaryAsync(g => g.Key, g => g.ToList(), ct);
        return rows.Select(i => ToInvoiceDto(i, poMap.GetValueOrDefault(i.PoId, ""), linesByPo.GetValueOrDefault(i.PoId))).ToList();
    }

    public async Task<SupplierInvoiceDto?> GetInvoice(Guid id, CancellationToken ct)
    {
        var i = await _db.SupplierInvoices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return null;
        var po = await _db.PurchaseOrders.AsNoTracking().Select(p => new { p.Id, p.PoNumber }).SingleOrDefaultAsync(p => p.Id == i.PoId, ct);
        var lines = await _db.PurchaseOrderLines.AsNoTracking().Where(l => l.PurchaseOrderId == i.PoId).ToListAsync(ct);
        return ToInvoiceDto(i, po?.PoNumber ?? "", lines);
    }

    public async Task<Guid> CreateInvoice(Guid tenantId, CreateSupplierInvoiceRequest request, CancellationToken ct)
    {
        var po = await _db.PurchaseOrders.AsNoTracking()
            .SingleOrDefaultAsync(p => p.Id == request.PoId, ct)
            ?? throw new InvalidOperationException("Purchase order not found.");
        var seq = (await _db.SupplierInvoices.CountAsync(ct)) + 1;
        var inv = SupplierInvoice.Create(tenantId, request.PoId, po.PoNumber, po.SupplierId, po.SupplierName,
            request.InvoiceNumber, request.InvoiceDate, request.DueDate, request.TotalAmount, request.Notes, request.PaymentTerms);
        _db.SupplierInvoices.Add(inv);
        await _db.SaveChangesAsync(ct);
        return inv.Id;
    }

    public async Task RecordInvoicePayment(Guid id, RecordPaymentRequest request, CancellationToken ct)
    {
        var inv = await _db.SupplierInvoices.FindAsync([id], ct) ?? throw new InvalidOperationException("Invoice not found.");
        inv.RecordPayment(request.Amount);
        await _db.SaveChangesAsync(ct);
    }

    public async Task AttachInvoiceFile(Guid id, Stream content, string fileName, string contentType, CancellationToken ct)
    {
        var ext = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(ext))
            throw new InvalidOperationException($"File type '{ext}' is not allowed. Accepted: PDF, JPG, PNG, WebP.");

        var inv = await _db.SupplierInvoices.FindAsync([id], ct) ?? throw new InvalidOperationException("Invoice not found.");

        // Delete previous attachment if one exists
        if (inv.AttachmentKey is not null)
            await _attachmentStorage.Delete(inv.AttachmentKey, ct);

        var storageKey = await _attachmentStorage.Save(inv.TenantId, id, ext, content, ct);
        inv.SetAttachment(storageKey, fileName);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> GetInvoiceAttachment(Guid id, CancellationToken ct)
    {
        var inv = await _db.SupplierInvoices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Invoice not found.");
        if (inv.AttachmentKey is null || inv.AttachmentFileName is null)
            throw new InvalidOperationException("No attachment on this invoice.");

        var stream = await _attachmentStorage.Open(inv.AttachmentKey, ct);
        var ext = Path.GetExtension(inv.AttachmentFileName);
        var mime = MimeTypes.GetValueOrDefault(ext, "application/octet-stream");
        return (stream, inv.AttachmentFileName, mime);
    }

    private static SupplierInvoiceDto ToInvoiceDto(SupplierInvoice i, string poNumber, IEnumerable<PurchaseOrderLine>? lines = null)
    {
        var lineList = lines?.ToList();
        if (lineList is null or { Count: 0 })
            return new(i.Id, i.PoId, poNumber, i.SupplierId, i.SupplierName, i.InvoiceNumber,
                i.InvoiceDate, i.DueDate, i.TotalAmount, i.AmountPaid, i.Status, i.Notes, i.AttachmentFileName,
                PaymentTerms: i.PaymentTerms);

        var subTotal = lineList.Sum(l => Math.Round(l.OrderedQty * l.UnitPrice, 2));
        var taxAmount = lineList.Sum(l => Math.Round(l.OrderedQty * l.UnitPrice * l.TaxRatePercent / 100m, 2));
        var cgst = Math.Round(taxAmount / 2m, 2);
        var sgst = taxAmount - cgst;

        return new(i.Id, i.PoId, poNumber, i.SupplierId, i.SupplierName, i.InvoiceNumber,
            i.InvoiceDate, i.DueDate, i.TotalAmount, i.AmountPaid, i.Status, i.Notes, i.AttachmentFileName,
            subTotal, taxAmount, cgst, sgst, 0m, i.PaymentTerms);
    }

    // GRN
    public async Task<IReadOnlyList<GrnDto>> GetGrns(CancellationToken ct)
    {
        var rows = await _db.GoodsReceiptNotes.AsNoTracking().Include(g => g.Lines)
            .OrderByDescending(g => g.ReceivedDate).ToListAsync(ct);
        return rows.Select(ToGrnDto).ToList();
    }

    public async Task<GrnDto?> GetGrn(Guid id, CancellationToken ct)
    {
        var g = await _db.GoodsReceiptNotes.AsNoTracking().Include(g => g.Lines)
            .SingleOrDefaultAsync(g => g.Id == id, ct);
        return g is null ? null : ToGrnDto(g);
    }

    public async Task<Guid> CreateGrn(Guid tenantId, CreateGrnRequest request, CancellationToken ct)
    {
        var order = await _db.PurchaseOrders.Include(p => p.Lines)
            .SingleOrDefaultAsync(p => p.Id == request.PurchaseOrderId, ct)
            ?? throw new InvalidOperationException("Purchase order not found.");

        var seq = (await _db.GoodsReceiptNotes.CountAsync(ct)) + 1;
        var grnNumber = $"GRN-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var grn = GoodsReceiptNote.Create(tenantId, grnNumber, order.Id, order.PoNumber,
            order.SupplierId, order.SupplierName, request.ReceivedDate, request.Notes);

        foreach (var l in request.Lines)
            grn.AddLine(tenantId, l.PoLineId, l.ProductId, l.ProductName, l.ReceivedQty, l.UnitPrice);

        _db.GoodsReceiptNotes.Add(grn);
        await _db.SaveChangesAsync(ct);
        return grn.Id;
    }

    public async Task ConfirmGrn(Guid id, CancellationToken ct)
    {
        var grn = await _db.GoodsReceiptNotes.Include(g => g.Lines)
            .SingleOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new InvalidOperationException("GRN not found.");

        grn.Confirm();

        var order = await _db.PurchaseOrders.Include(p => p.Lines)
            .SingleOrDefaultAsync(p => p.Id == grn.PurchaseOrderId, ct);

        if (order is not null)
        {
            foreach (var grnLine in grn.Lines)
            {
                var poLine = order.Lines.SingleOrDefault(l => l.Id == grnLine.PoLineId);
                if (poLine is not null)
                    poLine.MarkReceived(poLine.ReceivedQty + grnLine.ReceivedQty);
            }

            var allReceived = order.Lines.All(l => l.ReceivedQty >= l.OrderedQty);
            if (allReceived) order.Receive();
            else if (order.Status == "Approved") order.PartiallyReceive();
        }

        await _db.SaveChangesAsync(ct);

        // Auto-trigger quality inspection on GRN confirm
        try
        {
            var lines = grn.Lines.Select(l => new CreateQualityLineRequest(l.ProductId, l.ProductName, (int)l.ReceivedQty)).ToList();
            await _quality.CreateInspection(grn.TenantId, new CreateInspectionRequest(
                "GRN", grn.Id, grn.SupplierName, $"Auto-generated from GRN {grn.GrnNumber}", lines), ct);
        }
        catch { /* quality trigger must never block receiving */ }
    }

    public async Task<ThreeWayMatchDto?> GetThreeWayMatch(Guid poId, CancellationToken ct)
    {
        var order = await _db.PurchaseOrders.AsNoTracking().Include(p => p.Lines)
            .SingleOrDefaultAsync(p => p.Id == poId, ct);
        if (order is null) return null;

        var grns = await _db.GoodsReceiptNotes.AsNoTracking().Include(g => g.Lines)
            .Where(g => g.PurchaseOrderId == poId && g.Status == "Confirmed").ToListAsync(ct);

        var invoices = await _db.SupplierInvoices.AsNoTracking()
            .Where(i => i.PoId == poId).ToListAsync(ct);

        var poValue = order.Lines.Sum(l => l.OrderedQty * l.UnitPrice);
        var grnValue = grns.Sum(g => g.Lines.Sum(l => l.ReceivedQty * l.UnitPrice));
        var invoiceValue = invoices.Sum(i => i.TotalAmount);
        var variance = Math.Round(invoiceValue - grnValue, 2);
        var isMatched = grnValue > 0 && Math.Abs(variance) <= grnValue * 0.01m;

        return new ThreeWayMatchDto(order.PoNumber, Math.Round(poValue, 2), Math.Round(grnValue, 2), Math.Round(invoiceValue, 2), isMatched, variance);
    }

    private static GrnDto ToGrnDto(GoodsReceiptNote g)
        => new(g.Id, g.GrnNumber, g.PurchaseOrderId, g.PoNumber, g.SupplierId, g.SupplierName,
            g.ReceivedDate, g.Status, g.Notes,
            g.Lines.Select(l => new GrnLineDto(l.Id, l.PoLineId, l.ProductId, l.ProductName, l.ReceivedQty, l.UnitPrice, l.ReceivedQty * l.UnitPrice)).ToList(),
            g.Lines.Sum(l => l.ReceivedQty * l.UnitPrice));

    public async Task<ApAgingDto> GetApAging(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var invoices = await _db.SupplierInvoices.AsNoTracking()
            .Where(i => i.Status != "Paid")
            .ToListAsync(ct);

        var buckets = new Dictionary<string, (int Count, decimal Total)>
        {
            ["Current"] = (0, 0),
            ["1–30 days"] = (0, 0),
            ["31–60 days"] = (0, 0),
            ["61–90 days"] = (0, 0),
            ["90+ days"] = (0, 0),
        };

        foreach (var inv in invoices)
        {
            var outstanding = inv.TotalAmount - inv.AmountPaid;
            if (outstanding <= 0) continue;

            string bucket;
            if (!inv.DueDate.HasValue || inv.DueDate.Value.Date >= today)
                bucket = "Current";
            else
            {
                var days = (today - inv.DueDate.Value.Date).Days;
                bucket = days <= 30 ? "1–30 days" : days <= 60 ? "31–60 days" : days <= 90 ? "61–90 days" : "90+ days";
            }

            var (count, total) = buckets[bucket];
            buckets[bucket] = (count + 1, total + outstanding);
        }

        var result = buckets
            .Select(kv => new ApAgingBucketDto(kv.Key, kv.Value.Count, kv.Value.Total))
            .ToList();
        return new ApAgingDto(DateTime.UtcNow, result, result.Sum(b => b.TotalOutstanding));
    }

    // ── Debit Notes ───────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<DebitNoteDto>> GetDebitNotes(CancellationToken ct)
    {
        var rows = await _db.DebitNotes.AsNoTracking().OrderByDescending(d => d.CreatedAt).ToListAsync(ct);
        return rows.Select(d => new DebitNoteDto(d.Id, d.DebitNoteNumber, d.InvoiceId, d.InvoiceNumber,
            d.SupplierName, d.DebitNoteDate, d.Amount, d.Reason, d.Status, d.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateDebitNote(Guid tenantId, CreateDebitNoteRequest request, CancellationToken ct)
    {
        var seq = (await _db.DebitNotes.CountAsync(ct)) + 1;
        var number = $"DN-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        string? invoiceNumber = null;
        if (request.InvoiceId.HasValue)
        {
            var invoice = await _db.SupplierInvoices.SingleOrDefaultAsync(i => i.Id == request.InvoiceId.Value, ct);
            invoiceNumber = invoice?.InvoiceNumber;
        }
        var dn = DebitNote.Create(tenantId, number, request.InvoiceId, invoiceNumber, request.SupplierName,
            request.DebitNoteDate, request.Amount, request.Reason);
        _db.DebitNotes.Add(dn);
        await _db.SaveChangesAsync(ct);
        return dn.Id;
    }

    public async Task ApproveDebitNote(Guid id, CancellationToken ct)
    {
        var dn = await _db.DebitNotes.SingleOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new InvalidOperationException("Debit note not found.");
        dn.Approve();
        await _db.SaveChangesAsync(ct);
    }

    // ── Purchase Requisitions ─────────────────────────────────────────────────

    public async Task<IReadOnlyList<RequisitionDto>> GetRequisitions(CancellationToken ct)
    {
        var rows = await _db.PurchaseRequisitions.Include(r => r.Lines).AsNoTracking().OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
        return rows.Select(ToRequisitionDto).ToList();
    }

    public async Task<RequisitionDto?> GetRequisition(Guid id, CancellationToken ct)
    {
        var r = await _db.PurchaseRequisitions.Include(r => r.Lines).AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, ct);
        return r is null ? null : ToRequisitionDto(r);
    }

    public async Task<Guid> CreateRequisition(Guid tenantId, CreateRequisitionRequest request, CancellationToken ct)
    {
        var seq = (await _db.PurchaseRequisitions.CountAsync(ct)) + 1;
        var req = PurchaseRequisition.Create(tenantId, $"PR-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}", request.RequestedBy, request.Department, request.Notes);
        foreach (var l in request.Lines)
            req.AddLine(tenantId, l.ProductId, l.ProductName, l.Qty, l.EstimatedUnitPrice, l.Notes);
        _db.PurchaseRequisitions.Add(req);
        await _db.SaveChangesAsync(ct);
        return req.Id;
    }

    public async Task SubmitRequisition(Guid id, CancellationToken ct)
    {
        var r = await _db.PurchaseRequisitions.SingleOrDefaultAsync(r => r.Id == id, ct) ?? throw new InvalidOperationException("Requisition not found.");
        r.Submit();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ApproveRequisition(Guid id, CancellationToken ct)
    {
        var r = await _db.PurchaseRequisitions.SingleOrDefaultAsync(r => r.Id == id, ct) ?? throw new InvalidOperationException("Requisition not found.");
        r.Approve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task RejectRequisition(Guid id, string reason, CancellationToken ct)
    {
        var r = await _db.PurchaseRequisitions.SingleOrDefaultAsync(r => r.Id == id, ct) ?? throw new InvalidOperationException("Requisition not found.");
        r.Reject(reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Guid> ConvertRequisitionToPo(Guid id, CancellationToken ct)
    {
        var req = await _db.PurchaseRequisitions.Include(r => r.Lines).SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new InvalidOperationException("Requisition not found.");
        if (req.Status != "Approved") throw new InvalidOperationException("Only approved requisitions can be converted.");

        var supplier = await _db.Suppliers.AsNoTracking().FirstOrDefaultAsync(ct);
        var supplierId = supplier?.Id ?? Guid.NewGuid();
        var supplierName = supplier?.Name ?? "TBD";

        var seq = (await _db.PurchaseOrders.CountAsync(ct)) + 1;
        var po = PurchaseOrder.Create(req.TenantId, $"PO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}", supplierId, supplierName, null, null);
        foreach (var l in req.Lines)
            po.AddLine(l.ProductId ?? Guid.NewGuid(), l.ProductName, l.Qty, l.EstimatedUnitPrice);
        _db.PurchaseOrders.Add(po);
        req.MarkConverted();
        await _db.SaveChangesAsync(ct);
        return po.Id;
    }

    private static RequisitionDto ToRequisitionDto(PurchaseRequisition r)
    {
        var lines = r.Lines.Select(l => new RequisitionLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.EstimatedUnitPrice, l.Notes)).ToList();
        var total = lines.Sum(l => l.Qty * l.EstimatedUnitPrice);
        return new RequisitionDto(r.Id, r.ReqNumber, r.RequestedBy, r.Department, r.RequestDate, r.Status, r.Notes, r.RejectionReason, total, r.CreatedAt, lines);
    }

    // Landed Costs
    public async Task<IReadOnlyList<LandedCostDto>> GetLandedCosts(Guid poId, CancellationToken ct)
    {
        var rows = await _db.LandedCosts.AsNoTracking()
            .Where(l => l.PoId == poId).OrderBy(l => l.CreatedAt).ToListAsync(ct);
        return rows.Select(l => new LandedCostDto(l.Id, l.PoId, l.PoNumber, l.CostType, l.Amount, l.AllocationMethod, l.Notes, l.CreatedAt)).ToList();
    }

    public async Task<LandedCostSummaryDto> GetLandedCostSummary(Guid poId, CancellationToken ct)
    {
        var po = await _db.PurchaseOrders.AsNoTracking().Include(p => p.Lines)
            .SingleOrDefaultAsync(p => p.Id == poId, ct)
            ?? throw new InvalidOperationException("PO not found.");
        var costs = await _db.LandedCosts.AsNoTracking().Where(l => l.PoId == poId).ToListAsync(ct);

        var totalPoValue = po.Lines.Sum(l => l.OrderedQty * l.UnitPrice);
        var totalLandedCosts = costs.Sum(c => c.Amount);

        var allocations = po.Lines.Select(line =>
        {
            var lineValue = line.OrderedQty * line.UnitPrice;
            var allocated = costs.Sum(c =>
            {
                if (c.AllocationMethod == "ByQty")
                {
                    var totalQty = po.Lines.Sum(l => l.OrderedQty);
                    return totalQty > 0 ? c.Amount * line.OrderedQty / totalQty : 0;
                }
                return totalPoValue > 0 ? c.Amount * lineValue / totalPoValue : 0;
            });
            return new LandedCostLineAllocation(line.ProductId, line.ProductName, Math.Round(allocated, 2));
        }).ToList();

        return new LandedCostSummaryDto(po.Id, po.PoNumber, totalPoValue, totalLandedCosts, allocations);
    }

    public async Task<Guid> AddLandedCost(Guid tenantId, CreateLandedCostRequest request, CancellationToken ct)
    {
        var po = await _db.PurchaseOrders.AsNoTracking().SingleOrDefaultAsync(p => p.Id == request.PoId, ct)
            ?? throw new InvalidOperationException("PO not found.");
        var lc = LandedCost.Create(tenantId, request.PoId, po.PoNumber, request.CostType, request.Amount, request.AllocationMethod, request.Notes);
        _db.LandedCosts.Add(lc);
        await _db.SaveChangesAsync(ct);
        return lc.Id;
    }

    public async Task UpdateLandedCost(Guid id, UpdateLandedCostRequest request, CancellationToken ct)
    {
        var lc = await _db.LandedCosts.SingleOrDefaultAsync(l => l.Id == id, ct)
            ?? throw new InvalidOperationException("Landed cost not found.");
        lc.Update(request.CostType, request.Amount, request.AllocationMethod, request.Notes);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteLandedCost(Guid id, CancellationToken ct)
    {
        var lc = await _db.LandedCosts.SingleOrDefaultAsync(l => l.Id == id, ct);
        if (lc is null) return;
        _db.LandedCosts.Remove(lc);
        await _db.SaveChangesAsync(ct);
    }

    // ── Supplier Ratings ─────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SupplierRatingDto>> GetSupplierRatings(Guid supplierId, CancellationToken ct)
    {
        var rows = await _db.SupplierRatings.AsNoTracking()
            .Where(r => r.SupplierId == supplierId)
            .OrderByDescending(r => r.RatedAt).ToListAsync(ct);
        return rows.Select(r => new SupplierRatingDto(r.Id, r.SupplierId, r.SupplierName, r.GrnId, r.GrnNumber, r.Score, r.Comment, r.RatedAt)).ToList();
    }

    public async Task RateSupplier(Guid tenantId, CreateSupplierRatingRequest request, CancellationToken ct)
    {
        var rating = SupplierRating.Create(tenantId, request.SupplierId, request.SupplierName, request.GrnId, request.GrnNumber, request.Score, request.Comment);
        _db.SupplierRatings.Add(rating);

        var supplier = await _db.Suppliers.FindAsync([request.SupplierId], ct);
        if (supplier is not null)
        {
            var allRatings = await _db.SupplierRatings.AsNoTracking()
                .Where(r => r.SupplierId == request.SupplierId).Select(r => r.Score).ToListAsync(ct);
            allRatings.Add(request.Score);
            supplier.UpdateRating(allRatings.Average(), allRatings.Count);
        }

        await _db.SaveChangesAsync(ct);
    }

    // ── Payment Schedules ─────────────────────────────────────────────────────

    public async Task<IReadOnlyList<PaymentScheduleDto>> GetPaymentSchedules(CancellationToken ct)
    {
        var rows = await _db.SupplierPaymentSchedules.AsNoTracking()
            .OrderBy(s => s.ScheduledDate).ToListAsync(ct);
        return rows.Select(ToScheduleDto).ToList();
    }

    public async Task<Guid> CreatePaymentSchedule(Guid tenantId, CreatePaymentScheduleRequest request, CancellationToken ct)
    {
        var schedule = SupplierPaymentSchedule.Create(tenantId, request.InvoiceId, request.InvoiceNumber,
            request.SupplierId, request.SupplierName, request.ScheduledDate, request.Amount, request.Notes);
        _db.SupplierPaymentSchedules.Add(schedule);
        await _db.SaveChangesAsync(ct);
        return schedule.Id;
    }

    public async Task MarkSchedulePaid(Guid id, CancellationToken ct)
    {
        var s = await _db.SupplierPaymentSchedules.FindAsync([id], ct) ?? throw new InvalidOperationException("Schedule not found.");
        s.MarkPaid();
        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelPaymentSchedule(Guid id, CancellationToken ct)
    {
        var s = await _db.SupplierPaymentSchedules.FindAsync([id], ct) ?? throw new InvalidOperationException("Schedule not found.");
        s.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    private static PaymentScheduleDto ToScheduleDto(SupplierPaymentSchedule s)
        => new(s.Id, s.InvoiceId, s.InvoiceNumber, s.SupplierId, s.SupplierName, s.ScheduledDate, s.Amount, s.Status, s.Notes, s.CreatedAt);

    // ── Purchase Budgets ──────────────────────────────────────────────────────

    public async Task<IReadOnlyList<PurchaseBudgetDto>> GetBudgets(int year, CancellationToken ct)
    {
        var rows = await _db.PurchaseBudgets.AsNoTracking()
            .Where(b => b.Year == year).OrderBy(b => b.Month).ToListAsync(ct);
        return rows.Select(b => new PurchaseBudgetDto(b.Id, b.Year, b.Month, b.BudgetAmount, b.Notes)).ToList();
    }

    public async Task<PurchaseBudgetSummaryDto> GetBudgetSummary(int year, CancellationToken ct)
    {
        var budgets = await _db.PurchaseBudgets.AsNoTracking()
            .Where(b => b.Year == year).ToListAsync(ct);

        var invoices = await _db.SupplierInvoices.AsNoTracking()
            .Where(i => i.InvoiceDate.Year == year).ToListAsync(ct);

        var monthNames = new[] { "", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

        var lines = Enumerable.Range(1, 12).Select(month =>
        {
            var budget = budgets.FirstOrDefault(b => b.Month == month);
            var actual = invoices.Where(i => i.InvoiceDate.Month == month).Sum(i => i.TotalAmount);
            var budgetAmt = budget?.BudgetAmount ?? 0m;
            return new PurchaseBudgetActualDto(month, monthNames[month], budgetAmt, actual, budgetAmt - actual);
        }).ToList();

        return new PurchaseBudgetSummaryDto(year, lines, lines.Sum(l => l.BudgetAmount), lines.Sum(l => l.ActualAmount));
    }

    public async Task<Guid> CreateBudget(Guid tenantId, CreatePurchaseBudgetRequest request, CancellationToken ct)
    {
        var existing = await _db.PurchaseBudgets.SingleOrDefaultAsync(b => b.Year == request.Year && b.Month == request.Month, ct);
        if (existing is not null)
        {
            existing.Update(request.BudgetAmount, request.Notes);
            await _db.SaveChangesAsync(ct);
            return existing.Id;
        }
        var budget = PurchaseBudget.Create(tenantId, request.Year, request.Month, request.BudgetAmount, request.Notes);
        _db.PurchaseBudgets.Add(budget);
        await _db.SaveChangesAsync(ct);
        return budget.Id;
    }

    public async Task UpdateBudget(Guid id, decimal amount, string? notes, CancellationToken ct)
    {
        var b = await _db.PurchaseBudgets.FindAsync([id], ct) ?? throw new InvalidOperationException("Budget not found.");
        b.Update(amount, notes);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteBudget(Guid id, CancellationToken ct)
    {
        var b = await _db.PurchaseBudgets.FindAsync([id], ct);
        if (b is null) return;
        _db.PurchaseBudgets.Remove(b);
        await _db.SaveChangesAsync(ct);
    }

    // ── PO Acknowledgement ────────────────────────────────────────────────────

    public async Task AcknowledgePo(Guid id, string? note, CancellationToken ct)
    {
        var o = await _db.PurchaseOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Acknowledge(note);
        await _db.SaveChangesAsync(ct);
    }

    // GetSuppliers already returns supplier data; update DTO mapping to include rating
    private static SupplierDto ToSupplierDto(Supplier s)
        => new(s.Id, s.Name, s.Email, s.Phone, s.ContactPerson, s.Address, s.AverageRating, s.RatingCount);
}
