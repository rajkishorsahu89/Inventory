namespace ERP.Modules.Maintenance.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record MaintenanceScheduleDto(
    Guid Id, string Title, Guid? AssetId, string? AssetName,
    string Frequency, DateTime NextDueDate, DateTime? LastCompletedAt,
    string? AssignedTo, string? Instructions, bool IsActive,
    Guid? PendingPoId, Guid? ActiveWorkOrderId, string? ActiveWorkOrderNumber,
    DateTime CreatedAt,
    string ScheduleType = "Time", string? MeterUnit = null,
    decimal? MeterThreshold = null, decimal? CurrentMeterReading = null,
    DateTime? LastMeterReadingAt = null);

public record MaintenanceWorkOrderDto(
    Guid Id, string WorkOrderNumber, Guid? ScheduleId, Guid? AssetId, string? AssetName,
    string Title, string? Description,
    string Status, string Priority, string? AssignedTo, DateTime DueDate,
    decimal EstimatedCost, decimal? ActualCost,
    DateTime? CompletedAt, string? Notes, DateTime CreatedAt,
    int? SlaResponseHours = null, int? SlaResolutionHours = null,
    DateTime? RespondedAt = null, bool ResponseBreached = false, bool ResolutionBreached = false,
    DateTime? OpenedAt = null);

public record MeterReadingDto(
    Guid Id, Guid ScheduleId, decimal ReadingValue, DateTime ReadingDate,
    string? ReadingBy, Guid? TriggeredWorkOrderId);

public record PartLineDto(
    Guid Id, Guid WorkOrderId, Guid? ProductId, string ProductName,
    decimal QtyRequired, string Unit, decimal QtyIssued, DateTime? IssuedAt);

public record AssetCostRow(string AssetName, decimal TotalCost, int WorkOrderCount);
public record MonthCostRow(int Month, string MonthName, decimal TotalCost, int Count);
public record StatusCountRow(string Status, int Count);

public record MaintenanceCostReportDto(
    IReadOnlyList<AssetCostRow> ByAsset,
    IReadOnlyList<MonthCostRow> ByMonth,
    IReadOnlyList<StatusCountRow> ByStatus,
    decimal TotalCost, int TotalWorkOrders, int SlaBreachCount);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateScheduleRequest(
    string Title, Guid? AssetId, string? AssetName,
    string Frequency, DateTime NextDueDate,
    string? AssignedTo, string? Instructions,
    string ScheduleType = "Time", string? MeterUnit = null, decimal? MeterThreshold = null);

public record UpdateScheduleRequest(
    string Title, Guid? AssetId, string? AssetName,
    string Frequency, DateTime NextDueDate,
    string? AssignedTo, string? Instructions,
    string ScheduleType = "Time", string? MeterUnit = null, decimal? MeterThreshold = null);

public record CreateWorkOrderRequest(
    Guid? ScheduleId, Guid? AssetId, string? AssetName,
    string Title, string? Description,
    string Priority, string? AssignedTo, DateTime DueDate,
    decimal EstimatedCost = 0,
    int? SlaResponseHours = null, int? SlaResolutionHours = null);

public record AddPartLineRequest(Guid? ProductId, string ProductName, decimal QtyRequired, string Unit);

public record GeneratePoRequest(Guid SupplierId, string SupplierName, DateTime? ExpectedDate, string? Notes);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IMaintenanceService
{
    Task<IReadOnlyList<MaintenanceScheduleDto>> GetSchedules(CancellationToken ct);
    Task<Guid> CreateSchedule(Guid tenantId, CreateScheduleRequest request, CancellationToken ct);
    Task UpdateSchedule(Guid id, UpdateScheduleRequest request, CancellationToken ct);
    Task ToggleSchedule(Guid id, CancellationToken ct);
    Task DeleteSchedule(Guid id, CancellationToken ct);

    // Meter readings
    Task<Guid?> LogMeterReading(Guid scheduleId, decimal readingValue, string? readingBy, Guid tenantId, CancellationToken ct);
    Task<IReadOnlyList<MeterReadingDto>> GetMeterReadings(Guid scheduleId, CancellationToken ct);

    Task<IReadOnlyList<MaintenanceWorkOrderDto>> GetWorkOrders(string? status, CancellationToken ct);
    Task<IReadOnlyList<MaintenanceWorkOrderDto>> GetWorkOrdersByAsset(Guid assetId, CancellationToken ct);
    Task<MaintenanceWorkOrderDto?> GetWorkOrder(Guid id, CancellationToken ct);
    Task<Guid> CreateWorkOrder(Guid tenantId, CreateWorkOrderRequest request, CancellationToken ct);
    Task UpdateWorkOrderStatus(Guid id, string status, string? notes, decimal? actualCost, CancellationToken ct);
    Task<Guid> GenerateWorkOrderFromSchedule(Guid scheduleId, CancellationToken ct);
    Task<Guid> GeneratePurchaseOrder(Guid scheduleId, Guid tenantId, Guid supplierId, string supplierName, DateTime? expectedDate, string? notes, CancellationToken ct);

    // Parts
    Task<IReadOnlyList<PartLineDto>> GetPartLines(Guid workOrderId, CancellationToken ct);
    Task<Guid> AddPartLine(Guid workOrderId, Guid tenantId, AddPartLineRequest request, CancellationToken ct);
    Task RemovePartLine(Guid lineId, CancellationToken ct);
    Task IssueParts(Guid workOrderId, Guid lineId, Guid currentUserId, string currentUserName, Guid tenantId, CancellationToken ct);

    // Reports
    Task<MaintenanceCostReportDto> GetCostReport(int year, Guid tenantId, CancellationToken ct);
}
