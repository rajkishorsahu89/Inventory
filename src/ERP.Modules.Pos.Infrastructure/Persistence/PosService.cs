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
        var last7Start = todayStart.AddDays(-6);

        var sales = await _db.Sales.AsNoTracking()
            .Where(s => s.Status == "Completed")
            .ToListAsync(ct);

        var todaySaleIds = sales.Where(s => s.SaleDate.Date == todayStart).Select(s => s.Id).ToHashSet();
        var todayLines = todaySaleIds.Count > 0
            ? await _db.SaleLines.AsNoTracking().Where(l => todaySaleIds.Contains(l.SaleId)).ToListAsync(ct)
            : [];

        var todaySales = sales.Where(s => s.SaleDate.Date == todayStart).ToList();
        var revenueToday = todaySales.Sum(s => s.TotalAmount);
        var avgSaleToday = todaySales.Count > 0 ? revenueToday / todaySales.Count : 0m;
        var itemsSoldToday = todayLines.Sum(l => l.Quantity);

        var last7Days = sales
            .Where(s => s.SaleDate.Date >= last7Start)
            .GroupBy(s => s.SaleDate.Date)
            .Select(g => new PosDailyBarDto(g.Key.ToString("yyyy-MM-dd"), g.Count(), g.Sum(s => s.TotalAmount)))
            .OrderBy(d => d.Date)
            .ToList();

        var recentSales = await _db.Sales.AsNoTracking()
            .Where(s => s.Status == "Completed")
            .OrderByDescending(s => s.SaleDate).ThenByDescending(s => s.CreatedAt)
            .Take(5)
            .Select(s => new PosRecentSaleDto(s.ReceiptNumber, s.CustomerName, s.TotalAmount, s.PaymentMethod, s.SaleDate))
            .ToListAsync(ct);

        var todayByPayment = todaySales
            .GroupBy(s => s.PaymentMethod)
            .Select(g => new PosTodayPaymentDto(g.Key, g.Count(), g.Sum(s => s.TotalAmount)))
            .OrderByDescending(p => p.Revenue)
            .ToList();

        // Peak hours: group today's sales by hour (local time)
        var hourlySalesToday = Enumerable.Range(0, 24)
            .Select(h => new PosHourlySalesDto(h, 0, 0m))
            .ToList<PosHourlySalesDto>();
        foreach (var grp in todaySales.GroupBy(s => s.SaleDate.ToLocalTime().Hour))
        {
            hourlySalesToday[grp.Key] = new PosHourlySalesDto(
                grp.Key, grp.Count(), grp.Sum(s => s.TotalAmount));
        }

        // Top 5 products today by qty
        var topProductsToday = todayLines
            .GroupBy(l => new { l.ProductCode, l.ProductName })
            .Select(g => new PosTopProductTodayDto(
                g.Key.ProductName, g.Key.ProductCode,
                g.Sum(l => l.Quantity), g.Sum(l => l.LineTotal)))
            .OrderByDescending(p => p.Qty)
            .Take(5)
            .ToList();

        return new PosDashboardDto(
            TotalSalesToday: todaySales.Count,
            RevenuToday: revenueToday,
            TotalSalesThisMonth: sales.Count(s => s.SaleDate >= monthStart),
            RevenueThisMonth: sales.Where(s => s.SaleDate >= monthStart).Sum(s => s.TotalAmount),
            TotalTransactions: sales.Count,
            AllTimeRevenue: sales.Sum(s => s.TotalAmount),
            AvgSaleToday: avgSaleToday,
            ItemsSoldToday: itemsSoldToday,
            Last7Days: last7Days,
            RecentSales: recentSales,
            TodayByPayment: todayByPayment,
            HourlySalesToday: hourlySalesToday,
            TopProductsToday: topProductsToday);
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
        if (sale is null) return null;
        var payments = await _db.SalePayments.AsNoTracking()
            .Where(p => p.SaleId == id)
            .Select(p => new PosSalePaymentDto(p.Method, p.Amount))
            .ToListAsync(ct);
        return ToDetailDto(sale, payments.Count > 0 ? payments : null);
    }

    public async Task<CreateSaleResult> CreateSale(Guid tenantId, CreatePosSaleRequest request, CancellationToken ct)
    {
        var receiptNumber = await GenerateReceiptNumber("POS", ct);
        var subTotal = request.Lines.Sum(l => l.Quantity * l.UnitPrice * (1 - l.DiscountPct / 100m));
        var paymentMethod = (request.Payments?.Count ?? 0) > 1 ? "Split" : request.PaymentMethod;
        var sale = PosSale.Create(tenantId, receiptNumber, request.SaleDate,
            request.CustomerName, request.CustomerPhone, request.CustomerAddress,
            subTotal, request.DiscountAmount, request.TaxAmount,
            paymentMethod, request.Notes, request.LoyaltyPointsUsed);
        foreach (var l in request.Lines)
            sale.AddLine(tenantId, l.ProductCode, l.ProductName, l.Quantity, l.UnitPrice, l.DiscountPct);
        _db.Sales.Add(sale);
        await _db.SaveChangesAsync(ct);

        if (request.Payments is { Count: > 0 })
        {
            foreach (var p in request.Payments)
                _db.SalePayments.Add(new PosSalePayment { TenantId = tenantId, SaleId = sale.Id, Method = p.Method, Amount = p.Amount });
            await _db.SaveChangesAsync(ct);
        }

        return new CreateSaleResult(sale.Id, sale.ReceiptNumber);
    }

    public async Task VoidSale(Guid id, CancellationToken ct)
    {
        var sale = await _db.Sales.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Sale not found.");
        sale.Void();
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Guid> ReturnSale(Guid tenantId, CreateReturnRequest request, CancellationToken ct)
    {
        var original = await _db.Sales.AsNoTracking().Include(s => s.Lines)
            .SingleOrDefaultAsync(s => s.Id == request.OriginalSaleId, ct)
            ?? throw new InvalidOperationException("Sale not found.");

        if (original.Status is "Voided" or "Return")
            throw new InvalidOperationException("Cannot return a voided or already-returned sale.");

        var receiptNumber = await GenerateReceiptNumber("RTN", ct);
        var returnLines = request.Lines
            .Select(rl =>
            {
                var l = original.Lines.Single(line => line.Id == rl.SaleLineId);
                return (l.ProductCode, l.ProductName, rl.ReturnQty, l.UnitPrice, l.DiscountPct);
            })
            .ToList();

        var subTotal = returnLines.Sum(l => l.ReturnQty * l.UnitPrice * (1 - l.DiscountPct / 100m));
        var returnSale = PosSale.Create(tenantId, receiptNumber, DateTime.UtcNow,
            original.CustomerName, original.CustomerPhone, original.CustomerAddress,
            subTotal, 0, 0, original.PaymentMethod,
            $"Return of {original.ReceiptNumber}. {request.Reason}".TrimEnd('.', ' '));
        returnSale.MarkAsReturn();

        foreach (var (code, name, qty, price, disc) in returnLines)
            returnSale.AddLine(tenantId, code, name, qty, price, disc);

        _db.Sales.Add(returnSale);
        await _db.SaveChangesAsync(ct);
        return returnSale.Id;
    }

    public async Task<IReadOnlyList<PosCustomerDto>> GetCustomers(CancellationToken ct)
    {
        var rows = await _db.Sales.AsNoTracking()
            .Where(s => s.CustomerName != null)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new { s.CustomerName, s.CustomerPhone, s.CustomerAddress })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.CustomerName)
            .Select(g =>
            {
                var best = g.FirstOrDefault(r => r.CustomerAddress != null) ?? g.First();
                return new PosCustomerDto(g.Key!, best.CustomerPhone, best.CustomerAddress);
            })
            .OrderBy(c => c.Name)
            .ToList();
    }

    public async Task<CustomerLoyaltyDto?> GetCustomerLoyalty(string name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var sales = await _db.Sales.AsNoTracking()
            .Where(s => s.CustomerName == name && s.Status == "Completed")
            .OrderByDescending(s => s.SaleDate)
            .ToListAsync(ct);
        if (sales.Count == 0) return null;

        var totalOrders = sales.Count;
        var totalSpend = sales.Sum(s => s.TotalAmount);
        var lastPurchase = sales.Max(s => (DateTime?)s.SaleDate);

        var tier = totalOrders >= 20 || totalSpend >= 50000 ? "Gold"
            : totalOrders >= 5 || totalSpend >= 5000 ? "Silver"
            : "Bronze";

        var earnedPoints = (int)(totalSpend / 10m);
        var usedPoints = sales.Sum(s => s.PointsUsed);
        var availablePoints = Math.Max(0, earnedPoints - usedPoints);

        return new CustomerLoyaltyDto(name, totalOrders, totalSpend, lastPurchase, tier, earnedPoints, usedPoints, availablePoints);
    }

    public async Task<GstSummaryDto> GetGstSummary(int? year, DateTime? from, DateTime? to, CancellationToken ct)
    {
        DateTime startDate, endDate;
        if (from.HasValue && to.HasValue)
        {
            startDate = from.Value.Date;
            endDate = to.Value.Date.AddDays(1);
        }
        else
        {
            var targetYear = year ?? DateTime.UtcNow.Year;
            startDate = new DateTime(targetYear, 1, 1);
            endDate = startDate.AddYears(1);
        }

        var sales = await _db.Sales.AsNoTracking()
            .Where(s => s.Status == "Completed" && s.SaleDate >= startDate && s.SaleDate < endDate)
            .ToListAsync(ct);

        var rows = sales
            .GroupBy(s => new { s.SaleDate.Year, s.SaleDate.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g =>
            {
                var totalGst = g.Sum(s => s.TaxAmount);
                var taxable = g.Sum(s => s.SubTotal - s.DiscountAmount);
                return new GstPeriodRowDto(
                    $"{g.Key.Year}-{g.Key.Month:D2}",
                    g.Count(),
                    Math.Round(taxable, 2),
                    Math.Round(totalGst / 2, 2),
                    Math.Round(totalGst / 2, 2),
                    Math.Round(totalGst, 2));
            }).ToList();

        var displayYear = from.HasValue ? from.Value.Year : (year ?? DateTime.UtcNow.Year);
        return new GstSummaryDto(displayYear, rows,
            Math.Round(rows.Sum(r => r.TaxableAmount), 2),
            Math.Round(rows.Sum(r => r.CgstAmount), 2),
            Math.Round(rows.Sum(r => r.SgstAmount), 2),
            Math.Round(rows.Sum(r => r.TotalGst), 2));
    }

    public async Task<PosReportsDto> GetReports(int? days, DateTime? from, DateTime? to, CancellationToken ct)
    {
        var cutoff = from?.Date ?? DateTime.UtcNow.Date.AddDays(-(days ?? 30) + 1);
        var endDate = to?.Date.AddDays(1) ?? DateTime.UtcNow.Date.AddDays(1);
        var periodDays = (endDate - cutoff).TotalDays;

        var sales = await _db.Sales.AsNoTracking()
            .Where(s => s.Status == "Completed" && s.SaleDate >= cutoff && s.SaleDate < endDate)
            .Include(s => s.Lines)
            .ToListAsync(ct);

        var prevCutoff = cutoff.AddDays(-periodDays);
        var prevRevenue = await _db.Sales.AsNoTracking()
            .Where(s => s.Status == "Completed" && s.SaleDate >= prevCutoff && s.SaleDate < cutoff)
            .SumAsync(s => (decimal?)s.TotalAmount, ct) ?? 0m;

        var voidedCount = await _db.Sales.AsNoTracking()
            .Where(s => s.Status == "Voided" && s.SaleDate >= cutoff && s.SaleDate < endDate)
            .CountAsync(ct);

        var totalSales = sales.Count;
        var totalRevenue = sales.Sum(s => s.TotalAmount);
        var avgSale = totalSales > 0 ? totalRevenue / totalSales : 0m;
        var totalItems = sales.Sum(s => s.Lines.Sum(l => l.Quantity));
        var avgItems = totalSales > 0 ? Math.Round((decimal)totalItems / totalSales, 1) : 0m;
        var growthPct = prevRevenue > 0 ? Math.Round((totalRevenue - prevRevenue) / prevRevenue * 100, 1) : 0m;

        var dailySales = sales
            .GroupBy(s => s.SaleDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new PosDailySalesDto(g.Key.ToString("yyyy-MM-dd"), g.Count(), g.Sum(s => s.TotalAmount)))
            .ToList();

        var paymentBreakdown = sales
            .GroupBy(s => s.PaymentMethod)
            .Select(g => new PosPaymentBreakdownDto(g.Key, g.Count(), g.Sum(s => s.TotalAmount)))
            .OrderByDescending(p => p.Revenue)
            .ToList();

        var topPayment = paymentBreakdown.FirstOrDefault()?.Method ?? "—";

        var topProducts = sales
            .SelectMany(s => s.Lines)
            .GroupBy(l => new { l.ProductCode, l.ProductName })
            .Select(g => new PosTopProductDto(g.Key.ProductName, g.Key.ProductCode, g.Sum(l => l.Quantity), g.Sum(l => l.LineTotal)))
            .OrderByDescending(p => p.TotalRevenue)
            .Take(10)
            .ToList();

        var topCustomers = sales
            .Where(s => s.CustomerName != null)
            .GroupBy(s => s.CustomerName!)
            .Select(g => new PosTopCustomerDto(g.Key, g.Count(), g.Sum(s => s.TotalAmount)))
            .OrderByDescending(c => c.TotalRevenue)
            .Take(10)
            .ToList();

        var salesByHour = sales
            .GroupBy(s => s.SaleDate.Hour)
            .Select(g => new PosHourlySalesDto(g.Key, g.Count(), g.Sum(s => s.TotalAmount)))
            .OrderBy(h => h.Hour)
            .ToList();

        var peakHour = salesByHour.Count > 0 ? salesByHour.OrderByDescending(h => h.Count).First().Hour : -1;

        string[] dayNames = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
        var salesByDow = sales
            .GroupBy(s => (int)s.SaleDate.DayOfWeek)
            .Select(g => new PosDayOfWeekSalesDto(dayNames[g.Key], g.Count(), g.Sum(s => s.TotalAmount)))
            .OrderBy(d => Array.IndexOf(dayNames, d.Day))
            .ToList();

        return new PosReportsDto(totalSales, totalRevenue, avgSale, topPayment,
            avgItems, peakHour, voidedCount, growthPct,
            dailySales, paymentBreakdown, topProducts, topCustomers,
            salesByHour, salesByDow);
    }

    public async Task<ShiftCloseDto> GetShiftClose(DateTime? date, CancellationToken ct)
    {
        var shiftDate = (date ?? DateTime.UtcNow).Date;
        var nextDay = shiftDate.AddDays(1);

        var sales = await _db.Sales.AsNoTracking()
            .Where(s => s.SaleDate >= shiftDate && s.SaleDate < nextDay)
            .ToListAsync(ct);

        var completed = sales.Where(s => s.Status == "Completed").ToList();
        var returns = sales.Where(s => s.Status == "Return").ToList();

        var byPayment = completed
            .GroupBy(s => s.PaymentMethod)
            .Select(g => new ShiftClosePaymentRow(g.Key, g.Count(), g.Sum(s => s.TotalAmount)))
            .OrderByDescending(r => r.Revenue)
            .ToList();

        var returnAmount = returns.Sum(s => s.TotalAmount);

        return new ShiftCloseDto(
            shiftDate,
            completed.Count, completed.Sum(s => s.TotalAmount),
            sales.Count(s => s.Status == "Voided"),
            returns.Count, returnAmount,
            completed.Sum(s => s.TotalAmount) - returnAmount,
            byPayment);
    }

    public async Task<Guid> SaveShiftClose(Guid tenantId, string closedBy, SaveShiftCloseRequest request, CancellationToken ct)
    {
        var record = ShiftCloseRecord.Create(
            tenantId, request.ShiftDate,
            request.CountedCash, request.RecordedCash,
            request.Notes, closedBy, request.Denominations);

        _db.ShiftCloseRecords.Add(record);
        await _db.SaveChangesAsync(ct);
        return record.Id;
    }

    public async Task<IReadOnlyList<ShiftCloseHistoryItemDto>> GetShiftCloseHistory(DateTime? from, DateTime? to, int limit, CancellationToken ct)
    {
        var query = _db.ShiftCloseRecords.AsNoTracking().Include(r => r.Denominations).AsQueryable();
        if (from.HasValue) query = query.Where(r => r.ShiftDate >= from.Value.Date);
        if (to.HasValue)   query = query.Where(r => r.ShiftDate <= to.Value.Date);
        var records = await query
            .OrderByDescending(r => r.ClosedAt)
            .Take(limit)
            .ToListAsync(ct);

        return records.Select(r => new ShiftCloseHistoryItemDto(
            r.Id, r.ShiftDate, r.CountedCash, r.RecordedCash, r.Variance,
            r.Notes, r.ClosedBy, r.ClosedAt,
            r.Denominations.Select(d => new SaveShiftCloseDenomination(d.Value, d.Count)).ToList()
        )).ToList();
    }

    public async Task<ProfitLossDto> GetProfitLoss(DateTime from, DateTime to, CancellationToken ct)
    {
        var endDate = to.Date.AddDays(1);

        var sales = await _db.Sales.AsNoTracking()
            .Where(s => s.SaleDate >= from.Date && s.SaleDate < endDate)
            .ToListAsync(ct);

        var completed = sales.Where(s => s.Status == "Completed").ToList();
        var returns = sales.Where(s => s.Status == "Return").ToList();

        var grossRevenue = completed.Sum(s => s.TotalAmount);
        var returnAmount = returns.Sum(s => s.TotalAmount);
        var taxCollected = completed.Sum(s => s.TaxAmount);
        var discountsGiven = completed.Sum(s => s.DiscountAmount);

        var byDay = completed
            .GroupBy(s => s.SaleDate.Date)
            .OrderBy(g => g.Key)
            .Select(g => new ProfitLossLineDto(g.Key.ToString("yyyy-MM-dd"), g.Sum(s => s.TotalAmount)))
            .ToList();

        return new ProfitLossDto(from, to, grossRevenue, returnAmount, grossRevenue - returnAmount,
            taxCollected, discountsGiven, byDay);
    }

    // Indian financial year prefix (Apr–Mar) + per-FY sequence counter
    private async Task<string> GenerateReceiptNumber(string prefix, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var fyStart = now.Month >= 4 ? now.Year : now.Year - 1;
        var fyLabel = $"{fyStart % 100:D2}-{(fyStart + 1) % 100:D2}";
        var fyStartDate = new DateTime(fyStart, 4, 1);
        var seq = await _db.Sales.CountAsync(s => s.SaleDate >= fyStartDate, ct) + 1;
        return $"{prefix}/{fyLabel}/{seq:D5}";
    }

    private static PosSaleDetailDto ToDetailDto(PosSale s, IReadOnlyList<PosSalePaymentDto>? payments = null)
        => new(s.Id, s.ReceiptNumber, s.SaleDate, s.CustomerName, s.CustomerPhone, s.CustomerAddress,
            s.SubTotal, s.DiscountAmount, s.TaxAmount, s.TotalAmount,
            s.PaymentMethod, s.Status, s.Notes, s.CreatedAt,
            s.Lines.Select(l => new PosSaleLineDto(l.Id, l.ProductCode, l.ProductName, l.Quantity, l.UnitPrice, l.DiscountPct, l.LineTotal)).ToList(),
            payments);

    public async Task<IReadOnlyList<PosDiscountRuleDto>> GetDiscountRules(CancellationToken ct)
    {
        return await _db.DiscountRules.AsNoTracking()
            .OrderBy(r => r.Category)
            .Select(r => new PosDiscountRuleDto(r.Id, r.Category, r.DiscountPct, r.MinCartValue, r.ValidFrom, r.ValidTo, r.IsActive))
            .ToListAsync(ct);
    }

    public async Task<Guid> CreateDiscountRule(Guid tenantId, SaveDiscountRuleRequest request, CancellationToken ct)
    {
        var rule = new PosDiscountRule
        {
            TenantId = tenantId,
            Category = request.Category,
            DiscountPct = request.DiscountPct,
            MinCartValue = request.MinCartValue,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
        };
        _db.DiscountRules.Add(rule);
        await _db.SaveChangesAsync(ct);
        return rule.Id;
    }

    public async Task UpdateDiscountRule(Guid id, Guid tenantId, SaveDiscountRuleRequest request, CancellationToken ct)
    {
        var rule = await _db.DiscountRules.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId, ct)
                   ?? throw new InvalidOperationException("Rule not found");
        rule.Category = request.Category;
        rule.DiscountPct = request.DiscountPct;
        rule.MinCartValue = request.MinCartValue;
        rule.ValidFrom = request.ValidFrom;
        rule.ValidTo = request.ValidTo;
        rule.IsActive = request.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteDiscountRule(Guid id, Guid tenantId, CancellationToken ct)
    {
        var rule = await _db.DiscountRules.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId, ct);
        if (rule is null) return;
        _db.DiscountRules.Remove(rule);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PosDiscountRuleDto>> GetApplicableDiscounts(Guid tenantId, string[] categories, decimal cartValue, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return await _db.DiscountRules.AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.IsActive
                        && categories.Contains(r.Category)
                        && (r.MinCartValue == null || cartValue >= r.MinCartValue)
                        && (r.ValidFrom == null || r.ValidFrom <= now)
                        && (r.ValidTo == null || r.ValidTo >= now))
            .Select(r => new PosDiscountRuleDto(r.Id, r.Category, r.DiscountPct, r.MinCartValue, r.ValidFrom, r.ValidTo, r.IsActive))
            .ToListAsync(ct);
    }

    public async Task<PosHardwareSettingsDto> GetHardwareSettings(Guid tenantId, CancellationToken ct)
    {
        var s = await _db.HardwareSettings.AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);
        if (s is null) return new PosHardwareSettingsDto(null, null, false);
        return new PosHardwareSettingsDto(s.CashDrawerWebhookUrl, s.ReceiptPrinterWebhookUrl, s.PrintReceiptOnSale);
    }

    public async Task SaveHardwareSettings(Guid tenantId, SaveHardwareSettingsRequest request, CancellationToken ct)
    {
        var existing = await _db.HardwareSettings.FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);
        if (existing is null)
        {
            _db.HardwareSettings.Add(new PosHardwareSettings
            {
                TenantId = tenantId,
                CashDrawerWebhookUrl = request.CashDrawerWebhookUrl,
                ReceiptPrinterWebhookUrl = request.ReceiptPrinterWebhookUrl,
                PrintReceiptOnSale = request.PrintReceiptOnSale,
            });
        }
        else
        {
            existing.CashDrawerWebhookUrl = request.CashDrawerWebhookUrl;
            existing.ReceiptPrinterWebhookUrl = request.ReceiptPrinterWebhookUrl;
            existing.PrintReceiptOnSale = request.PrintReceiptOnSale;
        }
        await _db.SaveChangesAsync(ct);
    }
}
