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
}
