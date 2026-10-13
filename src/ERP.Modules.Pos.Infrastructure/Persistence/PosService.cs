using ERP.Modules.Pos.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Pos.Infrastructure.Persistence;

public class PosService : IPosService
{
    private readonly PosDbContext _db;

    public PosService(PosDbContext db) => _db = db;

    public async Task<PosDashboardDto> GetDashboard(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var sales = await _db.Sales.AsNoTracking()
            .Where(s => s.Status == "Completed")
            .ToListAsync(ct);

        return new PosDashboardDto(
            TotalSalesToday: sales.Count(s => s.SaleDate >= todayStart),
            RevenuToday: sales.Where(s => s.SaleDate >= todayStart).Sum(s => s.TotalAmount),
            TotalSalesThisMonth: sales.Count(s => s.SaleDate >= monthStart),
            RevenueThisMonth: sales.Where(s => s.SaleDate >= monthStart).Sum(s => s.TotalAmount),
            TotalTransactions: sales.Count,
            AllTimeRevenue: sales.Sum(s => s.TotalAmount));
    }

    public async Task<IReadOnlyList<PosSaleSummaryDto>> GetSales(int? year, int? month, CancellationToken ct)
    {
        var query = _db.Sales.AsNoTracking().AsQueryable();
        if (year.HasValue)
            query = query.Where(s => s.SaleDate.Year == year.Value);
        if (month.HasValue)
            query = query.Where(s => s.SaleDate.Month == month.Value);

        var rows = await query.OrderByDescending(s => s.SaleDate).ThenByDescending(s => s.CreatedAt).ToListAsync(ct);
        return rows.Select(s => new PosSaleSummaryDto(s.Id, s.ReceiptNumber, s.SaleDate, s.CustomerName, s.CustomerPhone, s.TotalAmount, s.PaymentMethod, s.Status, s.CreatedAt)).ToList();
    }

    public async Task<PosSaleDetailDto?> GetSale(Guid id, CancellationToken ct)
    {
        var sale = await _db.Sales.AsNoTracking().Include(s => s.Lines)
            .SingleOrDefaultAsync(s => s.Id == id, ct);
        return sale is null ? null : ToDetailDto(sale);
    }

    public async Task<Guid> CreateSale(Guid tenantId, CreatePosSaleRequest request, CancellationToken ct)
    {
        var seq = (await _db.Sales.CountAsync(ct)) + 1;
        var receiptNumber = $"POS-{seq:D8}";
        var subTotal = request.Lines.Sum(l => l.Quantity * l.UnitPrice * (1 - l.DiscountPct / 100m));
        var sale = PosSale.Create(tenantId, receiptNumber, request.SaleDate,
            request.CustomerName, request.CustomerPhone, request.CustomerAddress,
            subTotal, request.DiscountAmount, request.TaxAmount,
            request.PaymentMethod, request.Notes);
        foreach (var l in request.Lines)
            sale.AddLine(tenantId, l.ProductCode, l.ProductName, l.Quantity, l.UnitPrice, l.DiscountPct);
        _db.Sales.Add(sale);
        await _db.SaveChangesAsync(ct);
        return sale.Id;
    }

    public async Task VoidSale(Guid id, CancellationToken ct)
    {
        var sale = await _db.Sales.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Sale not found.");
        sale.Void();
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PosCustomerDto>> GetCustomers(CancellationToken ct)
    {
        var rows = await _db.Sales.AsNoTracking()
            .Where(s => s.CustomerName != null)
            .Select(s => new { s.CustomerName, s.CustomerPhone, s.CustomerAddress })
            .Distinct()
            .OrderBy(s => s.CustomerName)
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.CustomerName)
            .Select(g => new PosCustomerDto(g.Key!, g.First().CustomerPhone, g.First().CustomerAddress))
            .ToList();
    }

    private static PosSaleDetailDto ToDetailDto(PosSale s)
        => new(s.Id, s.ReceiptNumber, s.SaleDate, s.CustomerName, s.CustomerPhone, s.CustomerAddress,
            s.SubTotal, s.DiscountAmount, s.TaxAmount, s.TotalAmount,
            s.PaymentMethod, s.Status, s.Notes, s.CreatedAt,
            s.Lines.Select(l => new PosSaleLineDto(l.Id, l.ProductCode, l.ProductName, l.Quantity, l.UnitPrice, l.DiscountPct, l.LineTotal)).ToList());
}
