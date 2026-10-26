using ERP.Modules.Maintenance.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Maintenance.Infrastructure.Persistence;

public class MaintenanceService : IMaintenanceService
{
    private readonly MaintenanceDbContext _db;

    public MaintenanceService(MaintenanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<MaintenanceScheduleDto>> GetSchedules(CancellationToken ct)
    {
        var rows = await _db.Schedules.AsNoTracking()
            .OrderByDescending(s => s.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<Guid> CreateSchedule(Guid tenantId, CreateScheduleRequest request, CancellationToken ct)
    {
        var schedule = new MaintenanceSchedule
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Title = request.Title,
            AssetId = request.AssetId,
            AssetName = request.AssetName,
            Frequency = request.Frequency,
            NextDueDate = request.NextDueDate,
            AssignedTo = request.AssignedTo,
            Instructions = request.Instructions,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Schedules.Add(schedule);
        await _db.SaveChangesAsync(ct);
        return schedule.Id;
    }

    public async Task UpdateSchedule(Guid id, UpdateScheduleRequest request, CancellationToken ct)
    {
        var schedule = await _db.Schedules.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Schedule not found.");
        schedule.Title = request.Title;
        schedule.AssetId = request.AssetId;
        schedule.AssetName = request.AssetName;
        schedule.Frequency = request.Frequency;
        schedule.NextDueDate = request.NextDueDate;
        schedule.AssignedTo = request.AssignedTo;
        schedule.Instructions = request.Instructions;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleSchedule(Guid id, CancellationToken ct)
    {
        var schedule = await _db.Schedules.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Schedule not found.");
        schedule.IsActive = !schedule.IsActive;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteSchedule(Guid id, CancellationToken ct)
    {
        var schedule = await _db.Schedules.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Schedule not found.");
        _db.Schedules.Remove(schedule);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MaintenanceWorkOrderDto>> GetWorkOrders(string? status, CancellationToken ct)
    {
        var q = _db.WorkOrders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(w => w.Status == status);
        var rows = await q.OrderByDescending(w => w.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<MaintenanceWorkOrderDto?> GetWorkOrder(Guid id, CancellationToken ct)
    {
        var w = await _db.WorkOrders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return w is null ? null : ToDto(w);
    }

    public async Task<Guid> CreateWorkOrder(Guid tenantId, CreateWorkOrderRequest request, CancellationToken ct)
    {
        var seq = await _db.WorkOrders.CountAsync(ct) + 1;
        var wo = new MaintenanceWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            WorkOrderNumber = $"WO-{seq:D4}",
            ScheduleId = request.ScheduleId,
            Title = request.Title,
            Description = request.Description,
            Status = "Open",
            Priority = request.Priority,
            AssignedTo = request.AssignedTo,
            DueDate = request.DueDate,
            CreatedAt = DateTime.UtcNow,
        };
        _db.WorkOrders.Add(wo);
        await _db.SaveChangesAsync(ct);
        return wo.Id;
    }

    public async Task UpdateWorkOrderStatus(Guid id, string status, string? notes, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Work order not found.");
        wo.Status = status;
        if (notes != null) wo.Notes = notes;
        if (status == "Completed") wo.CompletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    private static MaintenanceScheduleDto ToDto(MaintenanceSchedule s) => new(
        s.Id, s.Title, s.AssetId, s.AssetName, s.Frequency, s.NextDueDate,
        s.LastCompletedAt, s.AssignedTo, s.Instructions, s.IsActive, s.CreatedAt);

    private static MaintenanceWorkOrderDto ToDto(MaintenanceWorkOrder w) => new(
        w.Id, w.WorkOrderNumber, w.ScheduleId, w.Title, w.Description,
        w.Status, w.Priority, w.AssignedTo, w.DueDate, w.CompletedAt, w.Notes, w.CreatedAt);
}
