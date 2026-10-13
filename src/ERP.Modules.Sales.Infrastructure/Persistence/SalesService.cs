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
}
