namespace ERP.Modules.Pos.Application;

// ── Core sale DTOs ────────────────────────────────────────────────────────────

public record PosSaleLineDto(Guid Id, string ProductCode, string ProductName, int Quantity, decimal UnitPrice, decimal DiscountPct, decimal LineTotal);
public record PosSaleSummaryDto(Guid Id, string ReceiptNumber, DateTime SaleDate, string? CustomerName, string? CustomerPhone, decimal TotalAmount, string PaymentMethod, string Status, DateTime CreatedAt);
public record PosSaleDetailDto(Guid Id, string ReceiptNumber, DateTime SaleDate, string? CustomerName, string? CustomerPhone, string? CustomerAddress, decimal SubTotal, decimal DiscountAmount, decimal TaxAmount, decimal TotalAmount, string PaymentMethod, string Status, string? Notes, DateTime CreatedAt, IReadOnlyList<PosSaleLineDto> Lines, IReadOnlyList<PosSalePaymentDto>? Payments = null);

// ── Dashboard DTOs ────────────────────────────────────────────────────────────

public record PosDailyBarDto(string Date, int Count, decimal Revenue);
public record PosRecentSaleDto(string ReceiptNumber, string? CustomerName, decimal TotalAmount, string PaymentMethod, DateTime SaleDate);
public record PosTodayPaymentDto(string Method, int Count, decimal Revenue);
public record PosTopProductTodayDto(string ProductName, string ProductCode, int Qty, decimal Revenue);
public record PosDashboardDto(
    int TotalSalesToday, decimal RevenuToday,
    int TotalSalesThisMonth, decimal RevenueThisMonth,
    int TotalTransactions, decimal AllTimeRevenue,
    decimal AvgSaleToday,
    int ItemsSoldToday,
    IReadOnlyList<PosDailyBarDto> Last7Days,
    IReadOnlyList<PosRecentSaleDto> RecentSales,
    IReadOnlyList<PosTodayPaymentDto> TodayByPayment,
    IReadOnlyList<PosHourlySalesDto> HourlySalesToday,
    IReadOnlyList<PosTopProductTodayDto> TopProductsToday);

// ── Report DTOs ───────────────────────────────────────────────────────────────

public record PosDailySalesDto(string Date, int Count, decimal Revenue);
public record PosPaymentBreakdownDto(string Method, int Count, decimal Revenue);
public record PosTopProductDto(string ProductName, string ProductCode, int TotalQty, decimal TotalRevenue);
public record PosTopCustomerDto(string CustomerName, int TotalOrders, decimal TotalRevenue);
public record PosHourlySalesDto(int Hour, int Count, decimal Revenue);
public record PosDayOfWeekSalesDto(string Day, int Count, decimal Revenue);
public record PosReportsDto(
    int TotalSales, decimal TotalRevenue, decimal AvgSaleValue, string TopPaymentMethod,
    decimal AvgItemsPerSale, int PeakHour, int TotalVoided, decimal RevenueGrowthPct,
    IReadOnlyList<PosDailySalesDto> DailySales,
    IReadOnlyList<PosPaymentBreakdownDto> PaymentBreakdown,
    IReadOnlyList<PosTopProductDto> TopProducts,
    IReadOnlyList<PosTopCustomerDto> TopCustomers,
    IReadOnlyList<PosHourlySalesDto> SalesByHour,
    IReadOnlyList<PosDayOfWeekSalesDto> SalesByDayOfWeek);

// ── GST & Loyalty DTOs ───────────────────────────────────────────────────────

public record GstPeriodRowDto(string Period, int InvoiceCount, decimal TaxableAmount, decimal CgstAmount, decimal SgstAmount, decimal TotalGst);
public record GstSummaryDto(int Year, IReadOnlyList<GstPeriodRowDto> Rows, decimal TotalTaxable, decimal TotalCgst, decimal TotalSgst, decimal TotalGst);

public record CustomerLoyaltyDto(string Name, int TotalOrders, decimal TotalSpend, DateTime? LastPurchase, string Tier, int EarnedPoints, int UsedPoints, int AvailablePoints);

// ── Requests ─────────────────────────────────────────────────────────────────

public record CreatePosSaleLineRequest(string ProductCode, string ProductName, int Quantity, decimal UnitPrice, decimal DiscountPct, Guid? ProductId = null);
public record PosSalePaymentDto(string Method, decimal Amount);
public record PosSalePaymentRequest(string Method, decimal Amount);
public record PosDiscountRuleDto(Guid Id, string Category, decimal DiscountPct, decimal? MinCartValue, DateTime? ValidFrom, DateTime? ValidTo, bool IsActive);
public record SaveDiscountRuleRequest(string Category, decimal DiscountPct, decimal? MinCartValue, DateTime? ValidFrom, DateTime? ValidTo, bool IsActive);
public record PosHardwareSettingsDto(string? CashDrawerWebhookUrl, string? ReceiptPrinterWebhookUrl, bool PrintReceiptOnSale);
public record SaveHardwareSettingsRequest(string? CashDrawerWebhookUrl, string? ReceiptPrinterWebhookUrl, bool PrintReceiptOnSale);

public record CreatePosSaleRequest(DateTime SaleDate, string? CustomerName, string? CustomerPhone, string? CustomerAddress, decimal DiscountAmount, decimal TaxAmount, string PaymentMethod, string? Notes, List<CreatePosSaleLineRequest> Lines, int LoyaltyPointsUsed = 0, List<PosSalePaymentRequest>? Payments = null);
public record CreateSaleResult(Guid Id, string ReceiptNumber);

public record ReturnLineRequest(Guid SaleLineId, int ReturnQty);
public record CreateReturnRequest(Guid OriginalSaleId, List<ReturnLineRequest> Lines, string Reason);

// ── Shift Close DTOs ─────────────────────────────────────────────────────────

public record ShiftClosePaymentRow(string Method, int Count, decimal Revenue);
public record ShiftCloseDto(
    DateTime ShiftDate,
    int TotalSales, decimal TotalRevenue,
    int VoidCount, int ReturnCount, decimal ReturnAmount,
    decimal NetRevenue,
    IReadOnlyList<ShiftClosePaymentRow> ByPaymentMethod);

public record SaveShiftCloseRequest(
    DateTime ShiftDate,
    decimal CountedCash,
    decimal RecordedCash,
    decimal Variance,
    string? Notes,
    List<SaveShiftCloseDenomination> Denominations);

public record SaveShiftCloseDenomination(int Value, int Count);

public record ShiftCloseHistoryItemDto(
    Guid Id,
    DateTime ShiftDate,
    decimal CountedCash,
    decimal RecordedCash,
    decimal Variance,
    string? Notes,
    string ClosedBy,
    DateTime ClosedAt,
    IReadOnlyList<SaveShiftCloseDenomination> Denominations);

// ── P&L DTOs ─────────────────────────────────────────────────────────────────

public record ProfitLossLineDto(string Label, decimal Amount);
public record ProfitLossDto(
    DateTime From, DateTime To,
    decimal GrossRevenue, decimal Returns, decimal NetRevenue,
    decimal TaxCollected, decimal DiscountsGiven,
    IReadOnlyList<ProfitLossLineDto> RevenueByDay);

// ── Interface ─────────────────────────────────────────────────────────────────

public record PosCustomerDto(string Name, string? Phone, string? Address);

public interface IPosService
{
    Task<PosDashboardDto> GetDashboard(CancellationToken ct);
    Task<IReadOnlyList<PosSaleSummaryDto>> GetSales(int? year, int? month, CancellationToken ct);
    Task<PosSaleDetailDto?> GetSale(Guid id, CancellationToken ct);
    Task<CreateSaleResult> CreateSale(Guid tenantId, CreatePosSaleRequest request, CancellationToken ct);
    Task VoidSale(Guid id, CancellationToken ct);
    Task<Guid> ReturnSale(Guid tenantId, CreateReturnRequest request, CancellationToken ct);
    Task<IReadOnlyList<PosCustomerDto>> GetCustomers(CancellationToken ct);
    Task<CustomerLoyaltyDto?> GetCustomerLoyalty(string name, CancellationToken ct);
    Task<GstSummaryDto> GetGstSummary(int? year, DateTime? from, DateTime? to, CancellationToken ct);
    Task<PosReportsDto> GetReports(int? days, DateTime? from, DateTime? to, CancellationToken ct);
    Task<ShiftCloseDto> GetShiftClose(DateTime? date, CancellationToken ct);
    Task<Guid> SaveShiftClose(Guid tenantId, string closedBy, SaveShiftCloseRequest request, CancellationToken ct);
    Task<IReadOnlyList<ShiftCloseHistoryItemDto>> GetShiftCloseHistory(DateTime? from, DateTime? to, int limit, CancellationToken ct);
    Task<ProfitLossDto> GetProfitLoss(DateTime from, DateTime to, CancellationToken ct);
    Task<IReadOnlyList<PosDiscountRuleDto>> GetDiscountRules(CancellationToken ct);
    Task<Guid> CreateDiscountRule(Guid tenantId, SaveDiscountRuleRequest request, CancellationToken ct);
    Task UpdateDiscountRule(Guid id, Guid tenantId, SaveDiscountRuleRequest request, CancellationToken ct);
    Task DeleteDiscountRule(Guid id, Guid tenantId, CancellationToken ct);
    Task<IReadOnlyList<PosDiscountRuleDto>> GetApplicableDiscounts(Guid tenantId, string[] categories, decimal cartValue, CancellationToken ct);
    Task<PosHardwareSettingsDto> GetHardwareSettings(Guid tenantId, CancellationToken ct);
    Task SaveHardwareSettings(Guid tenantId, SaveHardwareSettingsRequest request, CancellationToken ct);
}
