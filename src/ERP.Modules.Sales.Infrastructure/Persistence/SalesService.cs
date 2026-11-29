using ERP.Modules.Sales.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Sales.Infrastructure.Persistence;

public class SalesService : ISalesService
{
    private readonly SalesDbContext _db;

    public SalesService(SalesDbContext db) => _db = db;

    public async Task<IReadOnlyList<SalesOrderDto>> GetOrders(CancellationToken ct)
    {
        var rows = await _db.SalesOrders.AsNoTracking().Include(o => o.Lines)
            .OrderByDescending(o => o.OrderDate).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<SalesOrderDto?> GetOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.SalesOrders.AsNoTracking().Include(o => o.Lines).SingleOrDefaultAsync(o => o.Id == id, ct);
        return o is null ? null : ToDto(o);
    }

    public async Task<Guid> CreateOrder(Guid tenantId, CreateSalesOrderRequest request, CancellationToken ct)
    {
        var seq = (await _db.SalesOrders.CountAsync(ct)) + 1;
        var soNumber = $"SO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var order = SalesOrder.Create(tenantId, soNumber, request.CustomerName, request.CustomerEmail, request.CustomerPhone, request.Notes, request.Currency, request.ExchangeRate, request.SalesPerson);
        foreach (var l in request.Lines)
            order.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent);
        _db.SalesOrders.Add(order);
        await _db.SaveChangesAsync(ct);
        return order.Id;
    }

    public async Task SubmitOrder(Guid id, bool overrideCreditLimit, CancellationToken ct)
    {
        var o = await _db.SalesOrders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Order not found.");

        if (!overrideCreditLimit)
        {
            var customer = await _db.Customers.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Name == o.CustomerName && c.TenantId == o.TenantId, ct);
            if (customer?.CreditLimit is > 0)
            {
                var outstanding = await _db.CustomerInvoices.AsNoTracking()
                    .Where(i => i.CustomerName == o.CustomerName && i.Status != "Paid")
                    .SumAsync(i => i.TotalAmount - i.AmountPaid, ct);
                var orderTotal = o.Lines.Sum(l => l.Qty * l.UnitPrice * (1 + l.TaxRatePercent / 100));
                if (outstanding + orderTotal > customer.CreditLimit.Value)
                    throw new InvalidOperationException(
                        $"CREDIT_LIMIT_EXCEEDED|{customer.CreditLimit.Value:F2}|{outstanding:F2}|{orderTotal:F2}");
            }
        }

        o.Submit();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ConfirmOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.SalesOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Confirm();
        await _db.SaveChangesAsync(ct);
    }

    public async Task RejectOrder(Guid id, string reason, CancellationToken ct)
    {
        var o = await _db.SalesOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Reject(reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task FulfillOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.SalesOrders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Order not found.");
        o.Fulfill();

        // Auto-create a draft invoice if none exists yet for this SO
        var invoiceExists = await _db.CustomerInvoices.AnyAsync(i => i.SoId == id, ct);
        if (!invoiceExists && o.Lines.Count > 0)
        {
            var total = o.Lines.Sum(l => l.Qty * l.UnitPrice);
            var seq = (await _db.CustomerInvoices.CountAsync(ct)) + 1;
            var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
            var inv = CustomerInvoice.Create(o.TenantId, o.Id, o.SoNumber, o.CustomerName, o.CustomerEmail,
                invoiceNumber, DateTime.UtcNow, DateTime.UtcNow.AddDays(30), total, null);
            _db.CustomerInvoices.Add(inv);
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task PartialFulfillOrder(Guid id, PartialFulfillOrderRequest request, CancellationToken ct)
    {
        var o = await _db.SalesOrders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Order not found.");

        foreach (var req in request.Lines)
        {
            var line = o.Lines.FirstOrDefault(l => l.Id == req.LineId);
            if (line is not null) line.SetFulfilledQty(Math.Min(req.FulfilledQty, line.Qty));
        }

        bool allFulfilled = o.Lines.All(l => l.FulfilledQty >= l.Qty);
        if (allFulfilled)
            o.Fulfill();
        else
            o.PartialFulfill();

        // Create backorder for unfulfilled quantities
        var backorderLines = o.Lines.Where(l => l.FulfilledQty < l.Qty).ToList();
        if (!allFulfilled && backorderLines.Count > 0)
        {
            var seq = (await _db.SalesOrders.CountAsync(ct)) + 1;
            var boNumber = $"BO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
            var backorder = SalesOrder.Create(o.TenantId, boNumber, o.CustomerName, o.CustomerEmail, o.CustomerPhone,
                $"Backorder of {o.SoNumber}", o.Currency, o.ExchangeRate, o.SalesPerson);
            foreach (var l in backorderLines)
                backorder.AddLine(l.ProductId, l.ProductName, l.Qty - l.FulfilledQty, l.UnitPrice, l.TaxRatePercent);
            backorder.Confirm(); // auto-confirm backorder
            _db.SalesOrders.Add(backorder);
        }

        // Auto-create invoice for fulfilled portion
        var invoiceExists = await _db.CustomerInvoices.AnyAsync(i => i.SoId == id, ct);
        if (!invoiceExists)
        {
            var invoicedLines = o.Lines.Where(l => l.FulfilledQty > 0).ToList();
            if (invoicedLines.Count > 0)
            {
                var total = invoicedLines.Sum(l => l.FulfilledQty * l.UnitPrice);
                var invSeq = (await _db.CustomerInvoices.CountAsync(ct)) + 1;
                var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{invSeq:D4}";
                var inv = CustomerInvoice.Create(o.TenantId, o.Id, o.SoNumber, o.CustomerName, o.CustomerEmail,
                    invoiceNumber, DateTime.UtcNow, DateTime.UtcNow.AddDays(30), total, null);
                _db.CustomerInvoices.Add(inv);
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.SalesOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    private static SalesOrderDto ToDto(SalesOrder o)
        => new(o.Id, o.SoNumber, o.CustomerName, o.CustomerEmail, o.CustomerPhone, o.Status, o.OrderDate, o.Notes,
            o.Lines.Select(l => new SalesOrderLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent, l.FulfilledQty)).ToList(),
            o.Currency, o.ExchangeRate, o.RejectionReason, o.SalesPerson);

    // Customer master
    public async Task<IReadOnlyList<CustomerDto>> GetCustomers(CancellationToken ct)
    {
        var rows = await _db.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        return rows.Select(c => new CustomerDto(c.Id, c.Name, c.Email, c.Phone, c.ContactPerson, c.Address, c.IsActive, c.CreatedAt, c.CreditLimit)).ToList();
    }

    public async Task<Guid> CreateCustomer(Guid tenantId, CreateCustomerRequest request, CancellationToken ct)
    {
        var customer = Customer.Create(tenantId, request.Name, request.Email, request.Phone, request.ContactPerson, request.Address, request.CreditLimit);
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);
        return customer.Id;
    }

    public async Task UpdateCustomer(Guid id, UpdateCustomerRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Customer not found.");
        customer.Update(request.Name, request.Email, request.Phone, request.ContactPerson, request.Address, request.CreditLimit);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteCustomer(Guid id, CancellationToken ct)
    {
        var customer = await _db.Customers.FindAsync([id], ct);
        if (customer is null) return;
        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync(ct);
    }

    // Quotations
    public async Task<IReadOnlyList<SalesQuotationDto>> GetQuotations(CancellationToken ct)
    {
        var rows = await _db.SalesQuotations.AsNoTracking().Include(q => q.Lines)
            .OrderByDescending(q => q.QuoteDate).ToListAsync(ct);
        return rows.Select(ToQuotationDto).ToList();
    }

    public async Task<IReadOnlyList<SalesQuotationDto>> GetQuotationsByCustomerEmail(Guid tenantId, string email, CancellationToken ct)
    {
        var rows = await _db.SalesQuotations.IgnoreQueryFilters().AsNoTracking().Include(q => q.Lines)
            .Where(q => q.TenantId == tenantId && q.CustomerEmail == email && (q.Status == "Sent" || q.Status == "Draft"))
            .OrderByDescending(q => q.QuoteDate).ToListAsync(ct);
        return rows.Select(ToQuotationDto).ToList();
    }

    public async Task<SalesQuotationDto?> GetQuotation(Guid id, CancellationToken ct)
    {
        var q = await _db.SalesQuotations.AsNoTracking().Include(q => q.Lines).SingleOrDefaultAsync(q => q.Id == id, ct);
        return q is null ? null : ToQuotationDto(q);
    }

    public async Task<Guid> CreateQuotation(Guid tenantId, CreateQuotationRequest request, CancellationToken ct)
    {
        var seq = (await _db.SalesQuotations.CountAsync(ct)) + 1;
        var qn = $"QT-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var q = SalesQuotation.Create(tenantId, qn, request.CustomerName, request.CustomerEmail, request.CustomerPhone, request.ExpiryDate, request.Notes, request.SalesPerson);
        foreach (var l in request.Lines) q.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent);
        _db.SalesQuotations.Add(q);
        await _db.SaveChangesAsync(ct);
        return q.Id;
    }

    public async Task SendQuotation(Guid id, CancellationToken ct)
    {
        var q = await _db.SalesQuotations.FindAsync([id], ct) ?? throw new InvalidOperationException("Quotation not found.");
        q.Send(); await _db.SaveChangesAsync(ct);
    }

    public async Task AcceptQuotation(Guid id, CancellationToken ct)
    {
        var q = await _db.SalesQuotations.FindAsync([id], ct) ?? throw new InvalidOperationException("Quotation not found.");
        q.Accept(); await _db.SaveChangesAsync(ct);
    }

    public async Task RejectQuotation(Guid id, CancellationToken ct)
    {
        var q = await _db.SalesQuotations.FindAsync([id], ct) ?? throw new InvalidOperationException("Quotation not found.");
        q.Reject(); await _db.SaveChangesAsync(ct);
    }

    public async Task<Guid> ConvertQuotationToOrder(Guid id, CancellationToken ct)
    {
        var q = await _db.SalesQuotations.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Quotation not found.");
        var seq = (await _db.SalesOrders.CountAsync(ct)) + 1;
        var soNumber = $"SO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var order = SalesOrder.Create(q.TenantId, soNumber, q.CustomerName, q.CustomerEmail, q.CustomerPhone, q.Notes);
        foreach (var l in q.Lines) order.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent);
        _db.SalesOrders.Add(order);
        q.MarkConverted();
        await _db.SaveChangesAsync(ct);
        return order.Id;
    }

    private static SalesQuotationDto ToQuotationDto(SalesQuotation q)
        => new(q.Id, q.QuoteNumber, q.CustomerName, q.CustomerEmail, q.CustomerPhone, q.QuoteDate, q.ExpiryDate, q.Status, q.Notes,
            q.Lines.Select(l => new SalesQuotationLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.UnitPrice, l.TaxRatePercent)).ToList(), q.SalesPerson);

    // Customer invoices (AR)
    public async Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoices(CancellationToken ct)
    {
        var rows = await _db.CustomerInvoices.AsNoTracking()
            .OrderByDescending(i => i.InvoiceDate).ToListAsync(ct);
        var soIds = rows.Select(r => r.SoId).Distinct().ToList();
        var linesBySo = await _db.SalesOrderLines.AsNoTracking()
            .Where(l => soIds.Contains(l.SalesOrderId))
            .GroupBy(l => l.SalesOrderId)
            .ToDictionaryAsync(g => g.Key, g => g.ToList(), ct);
        return rows.Select(i => ToInvoiceDto(i, linesBySo.GetValueOrDefault(i.SoId))).ToList();
    }

    public async Task<CustomerInvoiceDto?> GetInvoice(Guid id, CancellationToken ct)
    {
        var i = await _db.CustomerInvoices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (i is null) return null;
        var lines = await _db.SalesOrderLines.AsNoTracking().Where(l => l.SalesOrderId == i.SoId).ToListAsync(ct);
        return ToInvoiceDto(i, lines);
    }

    public async Task<Guid> CreateInvoice(Guid tenantId, CreateCustomerInvoiceRequest request, CancellationToken ct)
    {
        var so = await _db.SalesOrders.AsNoTracking()
            .SingleOrDefaultAsync(o => o.Id == request.SoId, ct)
            ?? throw new InvalidOperationException("Sales order not found.");
        var seq = (await _db.CustomerInvoices.CountAsync(ct)) + 1;
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var inv = CustomerInvoice.Create(tenantId, request.SoId, so.SoNumber, so.CustomerName, so.CustomerEmail,
            invoiceNumber, request.InvoiceDate, request.DueDate, request.TotalAmount, request.Notes);
        _db.CustomerInvoices.Add(inv);
        await _db.SaveChangesAsync(ct);
        return inv.Id;
    }

    public async Task RecordInvoicePayment(Guid id, RecordInvoicePaymentRequest request, CancellationToken ct)
    {
        var inv = await _db.CustomerInvoices.FindAsync([id], ct) ?? throw new InvalidOperationException("Invoice not found.");
        inv.RecordPayment(request.Amount);
        await _db.SaveChangesAsync(ct);
    }

    private static CustomerInvoiceDto ToInvoiceDto(CustomerInvoice i, IEnumerable<SalesOrderLine>? lines = null)
    {
        var lineList = lines?.ToList();
        if (lineList is null or { Count: 0 })
            return new(i.Id, i.SoId, i.SoNumber, i.CustomerName, i.CustomerEmail, i.InvoiceNumber,
                i.InvoiceDate, i.DueDate, i.TotalAmount, i.AmountPaid, i.Status, i.Notes);

        var subTotal = lineList.Sum(l => Math.Round(l.Qty * l.UnitPrice, 2));
        var taxAmount = lineList.Sum(l => Math.Round(l.Qty * l.UnitPrice * l.TaxRatePercent / 100m, 2));
        var cgst = Math.Round(taxAmount / 2m, 2);
        var sgst = taxAmount - cgst;

        return new(i.Id, i.SoId, i.SoNumber, i.CustomerName, i.CustomerEmail, i.InvoiceNumber,
            i.InvoiceDate, i.DueDate, i.TotalAmount, i.AmountPaid, i.Status, i.Notes,
            subTotal, taxAmount, cgst, sgst, 0m);
    }

    public async Task<CustomerStatementDto?> GetCustomerStatement(Guid customerId, CancellationToken ct)
    {
        var customer = await _db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == customerId, ct);
        if (customer is null) return null;
        var invoices = await _db.CustomerInvoices.AsNoTracking()
            .Where(i => i.CustomerName == customer.Name)
            .OrderByDescending(i => i.InvoiceDate)
            .ToListAsync(ct);
        var lines = invoices.Select(i => new CustomerStatementLineDto(
            i.InvoiceNumber, i.InvoiceDate, i.DueDate, i.TotalAmount, i.AmountPaid,
            i.TotalAmount - i.AmountPaid, i.Status)).ToList();
        return new CustomerStatementDto(customer.Id, customer.Name,
            invoices.Sum(i => i.TotalAmount), invoices.Sum(i => i.AmountPaid),
            invoices.Sum(i => i.TotalAmount - i.AmountPaid), lines);
    }

    // Deliveries
    public async Task<IReadOnlyList<DeliveryDto>> GetDeliveries(CancellationToken ct)
    {
        var rows = await _db.Deliveries.AsNoTracking().Include(d => d.Lines)
            .OrderByDescending(d => d.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDeliveryDto).ToList();
    }

    public async Task<DeliveryDto?> GetDelivery(Guid id, CancellationToken ct)
    {
        var d = await _db.Deliveries.AsNoTracking().Include(d => d.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        return d is null ? null : ToDeliveryDto(d);
    }

    public async Task<Guid> CreateDelivery(Guid tenantId, CreateDeliveryRequest request, CancellationToken ct)
    {
        var so = await _db.SalesOrders.AsNoTracking().Include(o => o.Lines)
            .SingleOrDefaultAsync(o => o.Id == request.SoId, ct)
            ?? throw new InvalidOperationException("Sales order not found.");
        var seq = (await _db.Deliveries.CountAsync(ct)) + 1;
        var dn = $"DEL-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var d = Delivery.Create(tenantId, dn, so.Id, so.SoNumber, so.CustomerName,
            request.DeliveryAddress, request.ScheduledDate, request.TrackingNumber, request.Notes);

        if (request.Lines is { Count: > 0 })
        {
            foreach (var l in request.Lines)
                d.AddLine(tenantId, l.SoLineId, l.ProductId, l.ProductName, l.OrderedQty, l.DeliveredQty);
        }
        else
        {
            // Auto-populate lines from SO when none provided (full delivery assumed)
            foreach (var l in so.Lines)
                d.AddLine(tenantId, l.Id, l.ProductId, l.ProductName, l.Qty, l.Qty);
        }

        _db.Deliveries.Add(d);
        await _db.SaveChangesAsync(ct);
        return d.Id;
    }

    public async Task DispatchDelivery(Guid id, string? trackingNumber, CancellationToken ct)
    {
        var d = await _db.Deliveries.FindAsync([id], ct) ?? throw new InvalidOperationException("Delivery not found.");
        d.Dispatch(trackingNumber);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeliverDelivery(Guid id, CancellationToken ct)
    {
        var d = await _db.Deliveries.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Delivery not found.");
        d.MarkDelivered();

        // Check for partial delivery — create a backorder for remaining qty
        var backorderLines = d.Lines.Where(l => l.DeliveredQty < l.OrderedQty).ToList();
        if (backorderLines.Count > 0)
        {
            var originalSo = await _db.SalesOrders.AsNoTracking().Include(o => o.Lines)
                .SingleOrDefaultAsync(o => o.Id == d.SoId, ct);
            if (originalSo is not null)
            {
                var seq = (await _db.SalesOrders.CountAsync(ct)) + 1;
                var boNumber = $"BO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
                var backorder = SalesOrder.Create(originalSo.TenantId, boNumber,
                    originalSo.CustomerName, originalSo.CustomerEmail, originalSo.CustomerPhone,
                    $"Backorder of {originalSo.SoNumber}",
                    originalSo.Currency, originalSo.ExchangeRate);
                foreach (var bl in backorderLines)
                {
                    var soLine = originalSo.Lines.SingleOrDefault(l => l.Id == bl.SoLineId);
                    if (soLine is not null)
                        backorder.AddLine(soLine.ProductId, soLine.ProductName, bl.OrderedQty - bl.DeliveredQty, soLine.UnitPrice, soLine.TaxRatePercent);
                }
                _db.SalesOrders.Add(backorder);
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelDelivery(Guid id, CancellationToken ct)
    {
        var d = await _db.Deliveries.FindAsync([id], ct) ?? throw new InvalidOperationException("Delivery not found.");
        d.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    private static DeliveryDto ToDeliveryDto(Delivery d)
        => new(d.Id, d.DeliveryNumber, d.SoId, d.SoNumber, d.CustomerName,
            d.DeliveryAddress, d.ScheduledDate, d.ActualDate, d.Status,
            d.TrackingNumber, d.Notes, d.CreatedAt,
            d.Lines.Select(l => new DeliveryLineDto(l.Id, l.SoLineId, l.ProductId, l.ProductName, l.OrderedQty, l.DeliveredQty)).ToList());

    // Commissions
    public async Task<IReadOnlyList<SalesCommissionDto>> GetCommissions(CancellationToken ct)
    {
        var rows = await _db.SalesCommissions.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return rows.Select(ToCommissionDto).ToList();
    }

    public async Task<Guid> CreateCommission(Guid tenantId, CreateSalesCommissionRequest request, CancellationToken ct)
    {
        var c = SalesCommission.Create(tenantId, request.SalesPerson, request.PeriodFrom, request.PeriodTo,
            request.TotalSales, request.CommissionRate, request.Notes);
        _db.SalesCommissions.Add(c);
        await _db.SaveChangesAsync(ct);
        return c.Id;
    }

    public async Task ApproveCommission(Guid id, CancellationToken ct)
    {
        var c = await _db.SalesCommissions.FindAsync([id], ct) ?? throw new InvalidOperationException("Commission not found.");
        c.Approve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task PayCommission(Guid id, CancellationToken ct)
    {
        var c = await _db.SalesCommissions.FindAsync([id], ct) ?? throw new InvalidOperationException("Commission not found.");
        c.MarkPaid();
        await _db.SaveChangesAsync(ct);
    }

    private static SalesCommissionDto ToCommissionDto(SalesCommission c)
        => new(c.Id, c.SalesPerson, c.PeriodFrom, c.PeriodTo, c.TotalSales,
            c.CommissionRate, c.CommissionAmount, c.Status, c.Notes, c.CreatedAt);

    // ── Credit Notes ─────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<CreditNoteDto>> GetCreditNotes(CancellationToken ct)
    {
        var rows = await _db.CreditNotes.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return rows.Select(ToCreditNoteDto).ToList();
    }

    public async Task<Guid> CreateCreditNote(Guid tenantId, CreateCreditNoteRequest request, CancellationToken ct)
    {
        var invoice = await _db.CustomerInvoices.SingleOrDefaultAsync(i => i.Id == request.InvoiceId, ct)
            ?? throw new InvalidOperationException("Invoice not found.");
        var seq = (await _db.CreditNotes.CountAsync(ct)) + 1;
        var number = $"CN-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var cn = CreditNote.Create(tenantId, number, invoice.Id, invoice.InvoiceNumber,
            invoice.CustomerName, request.CreditNoteDate, request.Amount, request.Reason);
        _db.CreditNotes.Add(cn);
        await _db.SaveChangesAsync(ct);
        return cn.Id;
    }

    public async Task ApproveCreditNote(Guid id, CancellationToken ct)
    {
        var cn = await _db.CreditNotes.SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new InvalidOperationException("Credit note not found.");
        cn.Approve();
        await _db.SaveChangesAsync(ct);
    }

    private static CreditNoteDto ToCreditNoteDto(CreditNote c)
        => new(c.Id, c.CreditNoteNumber, c.InvoiceId, c.InvoiceNumber, c.CustomerName,
            c.CreditNoteDate, c.Amount, c.Reason, c.Status, c.CreatedAt);

    // ── Support Tickets ───────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SupportTicketDto>> GetTickets(CancellationToken ct)
    {
        var rows = await _db.SupportTickets.AsNoTracking().OrderByDescending(t => t.CreatedAt).ToListAsync(ct);
        return rows.Select(ToTicketDto).ToList();
    }

    public async Task<SupportTicketDetailDto?> GetTicket(Guid id, CancellationToken ct)
    {
        var t = await _db.SupportTickets.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id, ct);
        if (t is null) return null;
        var comments = await _db.TicketComments.AsNoTracking()
            .Where(c => c.TicketId == id).OrderBy(c => c.CreatedAt).ToListAsync(ct);
        return new SupportTicketDetailDto(t.Id, t.TicketNumber, t.CustomerName, t.Subject,
            t.Description, t.Status, t.Priority, t.AssignedTo, t.CreatedAt, t.ResolvedAt,
            comments.Select(c => new TicketCommentDto(c.Id, c.Author, c.Content, c.CreatedAt)).ToList(),
            t.SlaResponseDue, t.SlaResolutionDue, t.SlaBreached, t.EscalationLevel);
    }

    public async Task<Guid> CreateTicket(Guid tenantId, CreateTicketRequest request, CancellationToken ct)
    {
        var seq = (await _db.SupportTickets.CountAsync(ct)) + 1;
        var number = $"TKT-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var ticket = SupportTicket.Create(tenantId, number, request.CustomerName, request.Subject, request.Description, request.Priority);
        _db.SupportTickets.Add(ticket);
        await _db.SaveChangesAsync(ct);
        return ticket.Id;
    }

    public async Task AssignTicket(Guid id, string assignedTo, CancellationToken ct)
    {
        var t = await _db.SupportTickets.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Ticket not found.");
        t.Assign(assignedTo);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ResolveTicket(Guid id, CancellationToken ct)
    {
        var t = await _db.SupportTickets.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Ticket not found.");
        t.Resolve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task CloseTicket(Guid id, CancellationToken ct)
    {
        var t = await _db.SupportTickets.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Ticket not found.");
        t.Close();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReopenTicket(Guid id, CancellationToken ct)
    {
        var t = await _db.SupportTickets.SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Ticket not found.");
        t.Reopen();
        await _db.SaveChangesAsync(ct);
    }

    public async Task AddComment(Guid tenantId, Guid ticketId, string author, string content, CancellationToken ct)
    {
        var comment = TicketComment.Create(tenantId, ticketId, author, content);
        _db.TicketComments.Add(comment);
        await _db.SaveChangesAsync(ct);
    }

    public async Task EscalateTicket(Guid id, CancellationToken ct)
    {
        var t = await _db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Ticket not found.");
        t.CheckSlaBreach();
        t.Escalate();
        await _db.SaveChangesAsync(ct);
    }

    // ── Sales Returns ─────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<SalesReturnDto>> GetReturns(CancellationToken ct)
    {
        var rows = await _db.SalesReturns.AsNoTracking().Include(r => r.Lines)
            .OrderByDescending(r => r.ReturnDate).ToListAsync(ct);
        return rows.Select(r => new SalesReturnDto(r.Id, r.ReturnNumber, r.SalesOrderId, r.SoNumber,
            r.CustomerName, r.ReturnDate, r.Reason, r.Status, r.Notes,
            r.Lines.Select(l => new SalesReturnLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.UnitPrice)).ToList())).ToList();
    }

    public async Task<Guid> CreateReturn(Guid tenantId, CreateSalesReturnRequest request, CancellationToken ct)
    {
        var seq = (await _db.SalesReturns.CountAsync(ct)) + 1;
        var number = $"RET-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        SalesOrder? so = null;
        if (request.SalesOrderId.HasValue)
            so = await _db.SalesOrders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == request.SalesOrderId.Value, ct);
        var ret = SalesReturn.Create(tenantId, number, request.SalesOrderId, so?.SoNumber, request.CustomerName, request.Reason, request.Notes);
        foreach (var l in request.Lines)
            ret.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice);
        _db.SalesReturns.Add(ret);
        await _db.SaveChangesAsync(ct);
        return ret.Id;
    }

    public async Task ApproveReturn(Guid id, CancellationToken ct)
    {
        var r = await _db.SalesReturns.FindAsync([id], ct) ?? throw new InvalidOperationException("Return not found.");
        r.Approve();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReceiveReturn(Guid id, CancellationToken ct)
    {
        var r = await _db.SalesReturns.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new InvalidOperationException("Return not found.");
        r.Receive();
        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelReturn(Guid id, CancellationToken ct)
    {
        var r = await _db.SalesReturns.FindAsync([id], ct) ?? throw new InvalidOperationException("Return not found.");
        r.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    // ── Dunning ───────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<OverdueInvoiceDto>> GetOverdueInvoices(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var invoices = await _db.CustomerInvoices.AsNoTracking()
            .Where(i => i.Status != "Paid" && (i.DueDate ?? i.InvoiceDate.AddDays(30)) < today)
            .OrderBy(i => i.DueDate ?? i.InvoiceDate.AddDays(30))
            .ToListAsync(ct);

        var result = new List<OverdueInvoiceDto>();
        foreach (var inv in invoices)
        {
            var balance = inv.TotalAmount - inv.AmountPaid;
            if (balance <= 0) continue;
            var due = inv.DueDate ?? inv.InvoiceDate.AddDays(30);
            var daysOverdue = (today - due.Date).Days;
            var maxLevel = await _db.DunningNotices.AsNoTracking()
                .Where(d => d.InvoiceId == inv.Id)
                .MaxAsync(d => (int?)d.Level, ct) ?? 0;
            result.Add(new OverdueInvoiceDto(inv.Id, inv.InvoiceNumber, inv.CustomerName, balance, due, daysOverdue, maxLevel));
        }
        return result;
    }

    public async Task<IReadOnlyList<DunningNoticeDto>> GetDunningNotices(CancellationToken ct)
    {
        var rows = await _db.DunningNotices.AsNoTracking().OrderByDescending(d => d.SentDate).ToListAsync(ct);
        return rows.Select(d => new DunningNoticeDto(d.Id, d.NoticeNumber, d.InvoiceId, d.InvoiceNumber,
            d.CustomerName, d.OutstandingAmount, d.DueDate, d.DaysOverdue, d.Level, d.SentDate, d.Status, d.Notes)).ToList();
    }

    public async Task<Guid> CreateDunningNotice(Guid tenantId, Guid invoiceId, CancellationToken ct)
    {
        var inv = await _db.CustomerInvoices.AsNoTracking().SingleOrDefaultAsync(i => i.Id == invoiceId, ct)
            ?? throw new InvalidOperationException("Invoice not found.");
        var balance = inv.TotalAmount - inv.AmountPaid;
        var due = inv.DueDate ?? inv.InvoiceDate.AddDays(30);
        var daysOverdue = (DateTime.UtcNow.Date - due.Date).Days;
        var maxLevel = await _db.DunningNotices.AsNoTracking()
            .Where(d => d.InvoiceId == invoiceId)
            .MaxAsync(d => (int?)d.Level, ct) ?? 0;
        var nextLevel = Math.Min(maxLevel + 1, 3);
        var seq = (await _db.DunningNotices.CountAsync(ct)) + 1;
        var number = $"DUN-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var notice = DunningNotice.Create(tenantId, number, invoiceId, inv.InvoiceNumber,
            inv.CustomerName, balance, due, daysOverdue, nextLevel);
        _db.DunningNotices.Add(notice);
        await _db.SaveChangesAsync(ct);
        return notice.Id;
    }

    // ── GST Summary ───────────────────────────────────────────────────────────

    public async Task<GstSummaryDto> GetGstSummary(int year, int month, CancellationToken ct)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1);

        var invoices = await _db.CustomerInvoices.AsNoTracking()
            .Where(i => i.InvoiceDate >= from && i.InvoiceDate < to)
            .ToListAsync(ct);

        var totalSales = invoices.Sum(i => i.TotalAmount);

        // Compute tax from actual SO line rates
        var soIds = invoices.Select(i => i.SoId).Distinct().ToList();
        var lines = await _db.SalesOrderLines.AsNoTracking()
            .Where(l => soIds.Contains(l.SalesOrderId))
            .ToListAsync(ct);

        var taxableOut = lines.Sum(l => Math.Round(l.Qty * l.UnitPrice, 2));
        var outputTax = lines.Sum(l => Math.Round(l.Qty * l.UnitPrice * l.TaxRatePercent / 100m, 2));
        var cgst = Math.Round(outputTax / 2, 2);
        var sgst = outputTax - cgst;

        var outputLines = new List<GstMonthLineDto>
        {
            new($"{year:D4}-{month:D2}", taxableOut, 0, cgst, sgst),
        };

        return new GstSummaryDto(year, month, totalSales, 0, outputTax, 0, outputTax, outputLines, new List<GstMonthLineDto>());
    }

    private static SupportTicketDto ToTicketDto(SupportTicket t)
        => new(t.Id, t.TicketNumber, t.CustomerName, t.Subject, t.Status, t.Priority, t.AssignedTo, t.CreatedAt, t.ResolvedAt,
            t.SlaResponseDue, t.SlaResolutionDue, t.SlaBreached, t.EscalationLevel);

    // Price Lists
    public async Task<IReadOnlyList<PriceListDto>> GetPriceLists(CancellationToken ct)
    {
        var rows = await _db.PriceLists.AsNoTracking().Include(p => p.Lines)
            .OrderBy(p => p.Name).ToListAsync(ct);
        return rows.Select(ToPriceListDto).ToList();
    }

    public async Task<PriceListDto?> GetPriceList(Guid id, CancellationToken ct)
    {
        var p = await _db.PriceLists.AsNoTracking().Include(p => p.Lines).SingleOrDefaultAsync(p => p.Id == id, ct);
        return p is null ? null : ToPriceListDto(p);
    }

    public async Task<Guid> CreatePriceList(Guid tenantId, CreatePriceListRequest request, CancellationToken ct)
    {
        var pl = PriceList.Create(tenantId, request.Name, request.Description);
        _db.PriceLists.Add(pl);
        await _db.SaveChangesAsync(ct);
        return pl.Id;
    }

    public async Task UpdatePriceList(Guid id, UpdatePriceListRequest request, CancellationToken ct)
    {
        var pl = await _db.PriceLists.SingleOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new InvalidOperationException("Price list not found.");
        pl.Update(request.Name, request.Description, request.IsActive);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeletePriceList(Guid id, CancellationToken ct)
    {
        var pl = await _db.PriceLists.SingleOrDefaultAsync(p => p.Id == id, ct);
        if (pl is null) return;
        _db.PriceLists.Remove(pl);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpsertPriceListLine(Guid priceListId, Guid tenantId, UpsertPriceListLineRequest request, CancellationToken ct)
    {
        var exists = await _db.PriceLists.AnyAsync(p => p.Id == priceListId, ct);
        if (!exists) throw new InvalidOperationException("Price list not found.");

        var existing = await _db.PriceListLines
            .FirstOrDefaultAsync(l => l.PriceListId == priceListId && l.ProductId == request.ProductId, ct);

        if (existing is not null)
            existing.Update(request.ProductName, request.UnitPrice);
        else
            _db.PriceListLines.Add(PriceListLine.Create(tenantId, priceListId, request.ProductId, request.ProductName, request.UnitPrice));

        await _db.SaveChangesAsync(ct);
    }

    public async Task RemovePriceListLine(Guid priceListId, Guid productId, CancellationToken ct)
    {
        var pl = await _db.PriceLists.Include(p => p.Lines).SingleOrDefaultAsync(p => p.Id == priceListId, ct);
        if (pl is null) return;
        pl.RemoveLine(productId);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<decimal?> GetProductPrice(Guid priceListId, Guid productId, CancellationToken ct)
    {
        var line = await _db.PriceListLines.AsNoTracking()
            .FirstOrDefaultAsync(l => l.PriceListId == priceListId && l.ProductId == productId, ct);
        return line?.UnitPrice;
    }

    private static PriceListDto ToPriceListDto(PriceList p) => new(
        p.Id, p.Name, p.Description, p.IsActive, p.CreatedAt,
        p.Lines.Select(l => new PriceListLineDto(l.Id, l.ProductId, l.ProductName, l.UnitPrice)).ToList());

    // ── AR Aging ──────────────────────────────────────────────────────────────

    public async Task<ArAgingDto> GetArAging(DateTime? asOf, DateTime? fromDate, CancellationToken ct)
    {
        var today = (asOf ?? DateTime.UtcNow).Date;
        var query = _db.CustomerInvoices.AsNoTracking().Where(i => i.Status != "Paid");
        if (fromDate.HasValue)
            query = query.Where(i => i.InvoiceDate >= fromDate.Value.Date);
        if (asOf.HasValue)
            query = query.Where(i => i.InvoiceDate <= asOf.Value.Date);
        var invoices = await query.ToListAsync(ct);

        var grouped = invoices
            .GroupBy(i => i.CustomerName)
            .Select(g =>
            {
                decimal current = 0, d30 = 0, d60 = 0, d90 = 0, over90 = 0;
                foreach (var inv in g)
                {
                    var balance = inv.TotalAmount - inv.AmountPaid;
                    if (balance <= 0) continue;
                    var due = inv.DueDate ?? inv.InvoiceDate.AddDays(30);
                    var daysOverdue = (today - due.Date).Days;
                    if      (daysOverdue <= 0)  current += balance;
                    else if (daysOverdue <= 30) d30     += balance;
                    else if (daysOverdue <= 60) d60     += balance;
                    else if (daysOverdue <= 90) d90     += balance;
                    else                        over90  += balance;
                }
                return new ArAgingLineDto(g.Key, current, d30, d60, d90, over90, current + d30 + d60 + d90 + over90);
            })
            .Where(l => l.Total > 0)
            .OrderByDescending(l => l.Total)
            .ToList();

        return new ArAgingDto(
            grouped.Sum(l => l.Current),
            grouped.Sum(l => l.Days30),
            grouped.Sum(l => l.Days60),
            grouped.Sum(l => l.Days90),
            grouped.Sum(l => l.Over90),
            grouped.Sum(l => l.Total),
            grouped);
    }
}
