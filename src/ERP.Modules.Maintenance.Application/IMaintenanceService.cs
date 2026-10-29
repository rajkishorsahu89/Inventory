namespace ERP.Modules.Maintenance.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record MaintenanceScheduleDto(
    Guid Id, string Title, Guid? AssetId, string? AssetName,
    string Frequency, DateTime NextDueDate, DateTime? LastCompletedAt,
    string? AssignedTo, string? Instructions, bool IsActive,
    Guid? PendingPoId, Guid? ActiveWorkOrderId, string? ActiveWorkOrderNumber,
    DateTime CreatedAt);

public record MaintenanceWorkOrderDto(
    Guid Id, string WorkOrderNumber, Guid? ScheduleId, Guid? AssetId, string? AssetName,
    string Title, string? Description,
    string Status, string Priority, string? AssignedTo, DateTime DueDate,
    decimal EstimatedCost, decimal? ActualCost,
    DateTime? CompletedAt, string? Notes, DateTime CreatedAt);

// ── Requests ──────────────────────────────────────────────────────────────────

public record CreateScheduleRequest(
    string Title, Guid? AssetId, string? AssetName,
    string Frequency, DateTime NextDueDate,
    string? AssignedTo, string? Instructions);

public record UpdateScheduleRequest(
    string Title, Guid? AssetId, string? AssetName,
    string Frequency, DateTime NextDueDate,
    string? AssignedTo, string? Instructions);

public record CreateWorkOrderRequest(
    Guid? ScheduleId, Guid? AssetId, string? AssetName,
    string Title, string? Description,
    string Priority, string? AssignedTo, DateTime DueDate,
    decimal EstimatedCost = 0);

public record GeneratePoRequest(Guid SupplierId, string SupplierName, DateTime? ExpectedDate, string? Notes);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IMaintenanceService
{
    Task<IReadOnlyList<MaintenanceScheduleDto>> GetSchedules(CancellationToken ct);
    Task<Guid> CreateSchedule(Guid tenantId, CreateScheduleRequest request, CancellationToken ct);
    Task UpdateSchedule(Guid id, UpdateScheduleRequest request, CancellationToken ct);
    Task ToggleSchedule(Guid id, CancellationToken ct);
    Task DeleteSchedule(Guid id, CancellationToken ct);

    Task<IReadOnlyList<MaintenanceWorkOrderDto>> GetWorkOrders(string? status, CancellationToken ct);
    Task<IReadOnlyList<MaintenanceWorkOrderDto>> GetWorkOrdersByAsset(Guid assetId, CancellationToken ct);
    Task<MaintenanceWorkOrderDto?> GetWorkOrder(Guid id, CancellationToken ct);
    Task<Guid> CreateWorkOrder(Guid tenantId, CreateWorkOrderRequest request, CancellationToken ct);
    Task UpdateWorkOrderStatus(Guid id, string status, string? notes, decimal? actualCost, CancellationToken ct);
    Task<Guid> GenerateWorkOrderFromSchedule(Guid scheduleId, CancellationToken ct);
    Task<Guid> GeneratePurchaseOrder(Guid scheduleId, Guid tenantId, Guid supplierId, string supplierName, DateTime? expectedDate, string? notes, CancellationToken ct);
}
