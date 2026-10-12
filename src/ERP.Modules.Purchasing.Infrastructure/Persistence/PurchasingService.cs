using ERP.Modules.Purchasing.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchasing.Infrastructure.Persistence;

public class PurchasingService : IPurchasingService
{
    private readonly PurchasingDbContext _db;

    public PurchasingService(PurchasingDbContext db) => _db = db;

    public async Task<IReadOnlyList<SupplierDto>> GetSuppliers(CancellationToken ct)
    {
        var rows = await _db.Suppliers.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync(ct);
        return rows.Select(s => new SupplierDto(s.Id, s.Name, s.Email, s.Phone, s.ContactPerson)).ToList();
    }

    public async Task<Guid> CreateSupplier(Guid tenantId, CreateSupplierRequest request, CancellationToken ct)
    {
        var s = Supplier.Create(tenantId, request.Name, request.Email, request.Phone, request.ContactPerson);
        _db.Suppliers.Add(s);
        await _db.SaveChangesAsync(ct);
        return s.Id;
    }

    public async Task UpdateSupplier(Guid id, UpdateSupplierRequest request, CancellationToken ct)
    {
        var s = await _db.Suppliers.FindAsync([id], ct) ?? throw new InvalidOperationException("Supplier not found.");
        s.Update(request.Name, request.Email, request.Phone, request.ContactPerson);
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
        var order = PurchaseOrder.Create(tenantId, poNumber, request.SupplierId, request.SupplierName, request.ExpectedDate, request.Notes);
        foreach (var l in request.Lines)
            order.AddLine(l.ProductId, l.ProductName, l.OrderedQty, l.UnitPrice);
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
            p.Lines.Select(l => new PurchaseOrderLineDto(l.Id, l.ProductId, l.ProductName, l.OrderedQty, l.ReceivedQty, l.UnitPrice)).ToList());
}
