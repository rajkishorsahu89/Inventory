namespace ERP.Modules.Maintenance.Application;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public record MaintenanceScheduleDto(
    Guid Id, string Title, Guid? AssetId, string? AssetName,
    string Frequency, DateTime NextDueDate, DateTime? LastCompletedAt,
    string? AssignedTo, string? Instructions, bool IsActive, DateTime CreatedAt);

public record MaintenanceWorkOrderDto(
    Guid Id, string WorkOrderNumber, Guid? ScheduleId, string Title, string? Description,
    string Status, string Priority, string? AssignedTo, DateTime DueDate,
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
    Guid? ScheduleId, string Title, string? Description,
    string Priority, string? AssignedTo, DateTime DueDate);

// ── Interface ─────────────────────────────────────────────────────────────────

public interface IMaintenanceService
{
    Task<IReadOnlyList<MaintenanceScheduleDto>> GetSchedules(CancellationToken ct);
    Task<Guid> CreateSchedule(Guid tenantId, CreateScheduleRequest request, CancellationToken ct);
    Task UpdateSchedule(Guid id, UpdateScheduleRequest request, CancellationToken ct);
    Task ToggleSchedule(Guid id, CancellationToken ct);
    Task DeleteSchedule(Guid id, CancellationToken ct);

    Task<IReadOnlyList<MaintenanceWorkOrderDto>> GetWorkOrders(string? status, CancellationToken ct);
    Task<MaintenanceWorkOrderDto?> GetWorkOrder(Guid id, CancellationToken ct);
    Task<Guid> CreateWorkOrder(Guid tenantId, CreateWorkOrderRequest request, CancellationToken ct);
    Task UpdateWorkOrderStatus(Guid id, string status, string? notes, CancellationToken ct);
}
