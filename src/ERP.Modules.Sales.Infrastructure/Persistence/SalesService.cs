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
        var order = SalesOrder.Create(tenantId, soNumber, request.CustomerName, request.CustomerEmail, request.CustomerPhone, request.Notes);
        foreach (var l in request.Lines)
            order.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice);
        _db.SalesOrders.Add(order);
        await _db.SaveChangesAsync(ct);
        return order.Id;
    }

    public async Task ConfirmOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.SalesOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Confirm();
        await _db.SaveChangesAsync(ct);
    }

    public async Task FulfillOrder(Guid id, CancellationToken ct)
    {
        var o = await _db.SalesOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Order not found.");
        o.Fulfill();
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
            o.Lines.Select(l => new SalesOrderLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.UnitPrice)).ToList());

    // Customer master
    public async Task<IReadOnlyList<CustomerDto>> GetCustomers(CancellationToken ct)
    {
        var rows = await _db.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        return rows.Select(c => new CustomerDto(c.Id, c.Name, c.Email, c.Phone, c.ContactPerson, c.Address, c.IsActive, c.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateCustomer(Guid tenantId, CreateCustomerRequest request, CancellationToken ct)
    {
        var customer = Customer.Create(tenantId, request.Name, request.Email, request.Phone, request.ContactPerson, request.Address);
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);
        return customer.Id;
    }

    public async Task UpdateCustomer(Guid id, UpdateCustomerRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Customer not found.");
        customer.Update(request.Name, request.Email, request.Phone, request.ContactPerson, request.Address);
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

    public async Task<SalesQuotationDto?> GetQuotation(Guid id, CancellationToken ct)
    {
        var q = await _db.SalesQuotations.AsNoTracking().Include(q => q.Lines).SingleOrDefaultAsync(q => q.Id == id, ct);
        return q is null ? null : ToQuotationDto(q);
    }

    public async Task<Guid> CreateQuotation(Guid tenantId, CreateQuotationRequest request, CancellationToken ct)
    {
        var seq = (await _db.SalesQuotations.CountAsync(ct)) + 1;
        var qn = $"QT-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var q = SalesQuotation.Create(tenantId, qn, request.CustomerName, request.CustomerEmail, request.CustomerPhone, request.ExpiryDate, request.Notes);
        foreach (var l in request.Lines) q.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice);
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
        foreach (var l in q.Lines) order.AddLine(l.ProductId, l.ProductName, l.Qty, l.UnitPrice);
        _db.SalesOrders.Add(order);
        q.MarkConverted();
        await _db.SaveChangesAsync(ct);
        return order.Id;
    }

    private static SalesQuotationDto ToQuotationDto(SalesQuotation q)
        => new(q.Id, q.QuoteNumber, q.CustomerName, q.CustomerEmail, q.CustomerPhone, q.QuoteDate, q.ExpiryDate, q.Status, q.Notes,
            q.Lines.Select(l => new SalesQuotationLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.UnitPrice)).ToList());

    // Customer invoices (AR)
    public async Task<IReadOnlyList<CustomerInvoiceDto>> GetInvoices(CancellationToken ct)
    {
        var rows = await _db.CustomerInvoices.AsNoTracking()
            .OrderByDescending(i => i.InvoiceDate).ToListAsync(ct);
        return rows.Select(ToInvoiceDto).ToList();
    }

    public async Task<CustomerInvoiceDto?> GetInvoice(Guid id, CancellationToken ct)
    {
        var i = await _db.CustomerInvoices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return i is null ? null : ToInvoiceDto(i);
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

    private static CustomerInvoiceDto ToInvoiceDto(CustomerInvoice i)
        => new(i.Id, i.SoId, i.SoNumber, i.CustomerName, i.CustomerEmail, i.InvoiceNumber,
            i.InvoiceDate, i.DueDate, i.TotalAmount, i.AmountPaid, i.Status, i.Notes);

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
        var rows = await _db.Deliveries.AsNoTracking().OrderByDescending(d => d.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDeliveryDto).ToList();
    }

    public async Task<DeliveryDto?> GetDelivery(Guid id, CancellationToken ct)
    {
        var d = await _db.Deliveries.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return d is null ? null : ToDeliveryDto(d);
    }

    public async Task<Guid> CreateDelivery(Guid tenantId, CreateDeliveryRequest request, CancellationToken ct)
    {
        var so = await _db.SalesOrders.AsNoTracking().SingleOrDefaultAsync(o => o.Id == request.SoId, ct)
            ?? throw new InvalidOperationException("Sales order not found.");
        var seq = (await _db.Deliveries.CountAsync(ct)) + 1;
        var dn = $"DEL-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var d = Delivery.Create(tenantId, dn, so.Id, so.SoNumber, so.CustomerName,
            request.DeliveryAddress, request.ScheduledDate, request.TrackingNumber, request.Notes);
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
        var d = await _db.Deliveries.FindAsync([id], ct) ?? throw new InvalidOperationException("Delivery not found.");
        d.MarkDelivered();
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
            d.TrackingNumber, d.Notes, d.CreatedAt);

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
}
