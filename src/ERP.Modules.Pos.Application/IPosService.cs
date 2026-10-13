namespace ERP.Modules.Pos.Application;

// ── DTOs ─────────────────────────────────────────────────────────────────────

public record PosSaleLineDto(Guid Id, string ProductCode, string ProductName, int Quantity, decimal UnitPrice, decimal DiscountPct, decimal LineTotal);
public record PosSaleSummaryDto(Guid Id, string ReceiptNumber, DateTime SaleDate, string? CustomerName, string? CustomerPhone, decimal TotalAmount, string PaymentMethod, string Status, DateTime CreatedAt);
public record PosSaleDetailDto(Guid Id, string ReceiptNumber, DateTime SaleDate, string? CustomerName, string? CustomerPhone, string? CustomerAddress, decimal SubTotal, decimal DiscountAmount, decimal TaxAmount, decimal TotalAmount, string PaymentMethod, string Status, string? Notes, DateTime CreatedAt, IReadOnlyList<PosSaleLineDto> Lines);

public record PosDashboardDto(int TotalSalesToday, decimal RevenuToday, int TotalSalesThisMonth, decimal RevenueThisMonth, int TotalTransactions, decimal AllTimeRevenue);

// ── Requests ─────────────────────────────────────────────────────────────────

public record CreatePosSaleLineRequest(string ProductCode, string ProductName, int Quantity, decimal UnitPrice, decimal DiscountPct);
public record CreatePosSaleRequest(DateTime SaleDate, string? CustomerName, string? CustomerPhone, string? CustomerAddress, decimal DiscountAmount, decimal TaxAmount, string PaymentMethod, string? Notes, List<CreatePosSaleLineRequest> Lines);

// ── Interface ─────────────────────────────────────────────────────────────────

public record PosCustomerDto(string Name, string? Phone, string? Address);

public interface IPosService
{
    Task<PosDashboardDto> GetDashboard(CancellationToken ct);
    Task<IReadOnlyList<PosSaleSummaryDto>> GetSales(int? year, int? month, CancellationToken ct);
    Task<PosSaleDetailDto?> GetSale(Guid id, CancellationToken ct);
    Task<Guid> CreateSale(Guid tenantId, CreatePosSaleRequest request, CancellationToken ct);
    Task VoidSale(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PosCustomerDto>> GetCustomers(CancellationToken ct);
}
