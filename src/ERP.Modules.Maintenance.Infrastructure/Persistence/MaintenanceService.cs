using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using ERP.Modules.Maintenance.Application;
using ERP.Modules.Purchasing.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Maintenance.Infrastructure.Persistence;

public class MaintenanceService : IMaintenanceService
{
    private readonly MaintenanceDbContext _db;
    private readonly IAssetService _assets;
    private readonly IPurchasingService _purchasing;
    private readonly ITenantContext _tenant;

    public MaintenanceService(MaintenanceDbContext db, IAssetService assets, IPurchasingService purchasing, ITenantContext tenant)
    {
        _db = db;
        _assets = assets;
        _purchasing = purchasing;
        _tenant = tenant;
    }

    public async Task<IReadOnlyList<MaintenanceScheduleDto>> GetSchedules(CancellationToken ct)
    {
        var schedules = await _db.Schedules.AsNoTracking()
            .OrderByDescending(s => s.CreatedAt).ToListAsync(ct);

        // Load active WOs for all schedules in one query
        var scheduleIds = schedules.Where(s => s.Id != Guid.Empty).Select(s => s.Id).ToHashSet();
        var activeWos = await _db.WorkOrders.AsNoTracking()
            .Where(w => w.ScheduleId != null && scheduleIds.Contains(w.ScheduleId!.Value)
                     && (w.Status == "Open" || w.Status == "InProgress"))
            .Select(w => new { w.ScheduleId, w.Id, w.WorkOrderNumber })
            .ToListAsync(ct);

        var activeWoMap = activeWos
            .GroupBy(w => w.ScheduleId!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        return schedules.Select(s =>
        {
            activeWoMap.TryGetValue(s.Id, out var awo);
            return new MaintenanceScheduleDto(
                s.Id, s.Title, s.AssetId, s.AssetName, s.Frequency, s.NextDueDate,
                s.LastCompletedAt, s.AssignedTo, s.Instructions, s.IsActive,
                s.PendingPoId,
                awo?.Id, awo?.WorkOrderNumber,
                s.CreatedAt);
        }).ToList();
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

    public async Task<IReadOnlyList<MaintenanceWorkOrderDto>> GetWorkOrdersByAsset(Guid assetId, CancellationToken ct)
    {
        var rows = await _db.WorkOrders.AsNoTracking()
            .Where(w => w.AssetId == assetId)
            .OrderByDescending(w => w.CreatedAt).ToListAsync(ct);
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
            AssetId = request.AssetId,
            AssetName = request.AssetName,
            Title = request.Title,
            Description = request.Description,
            Status = "Open",
            Priority = request.Priority,
            AssignedTo = request.AssignedTo,
            DueDate = request.DueDate,
            EstimatedCost = request.EstimatedCost,
            CreatedAt = DateTime.UtcNow,
        };
        _db.WorkOrders.Add(wo);
        await _db.SaveChangesAsync(ct);
        return wo.Id;
    }

    public async Task UpdateWorkOrderStatus(Guid id, string status, string? notes, decimal? actualCost, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Work order not found.");
        wo.Status = status;
        if (notes != null) wo.Notes = notes;
        if (status == "Completed")
        {
            wo.CompletedAt = DateTime.UtcNow;
            if (actualCost.HasValue) wo.ActualCost = actualCost;

            // Advance the linked schedule's next due date
            if (wo.ScheduleId.HasValue)
            {
                var schedule = await _db.Schedules.FindAsync([wo.ScheduleId.Value], ct);
                if (schedule != null)
                {
                    schedule.LastCompletedAt = wo.CompletedAt;
                    schedule.NextDueDate = AdvanceNextDueDate(schedule.NextDueDate, schedule.Frequency);
                }
            }

            // Auto-create asset maintenance log (best-effort)
            if (wo.AssetId.HasValue)
            {
                try
                {
                    await _assets.CreateMaintenanceLog(_tenant.TenantId, wo.AssetId.Value, new CreateMaintenanceRequest(
                        MaintenanceDate: wo.CompletedAt.Value,
                        Description: $"Work Order {wo.WorkOrderNumber}: {wo.Title}",
                        Vendor: null,
                        Cost: actualCost ?? 0,
                        Status: "Completed",
                        Notes: notes ?? wo.Notes), ct);
                }
                catch { }
            }
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Guid> GenerateWorkOrderFromSchedule(Guid scheduleId, CancellationToken ct)
    {
        var schedule = await _db.Schedules.FindAsync([scheduleId], ct)
            ?? throw new InvalidOperationException("Schedule not found.");

        // Return existing active WO instead of creating a duplicate
        var existing = await _db.WorkOrders
            .Where(w => w.ScheduleId == scheduleId && (w.Status == "Open" || w.Status == "InProgress"))
            .Select(w => w.Id)
            .FirstOrDefaultAsync(ct);
        if (existing != Guid.Empty) return existing;

        var seq = await _db.WorkOrders.CountAsync(ct) + 1;
        var wo = new MaintenanceWorkOrder
        {
            Id = Guid.NewGuid(),
            TenantId = schedule.TenantId,
            WorkOrderNumber = $"WO-{seq:D4}",
            ScheduleId = scheduleId,
            AssetId = schedule.AssetId,
            AssetName = schedule.AssetName,
            Title = schedule.Title,
            Description = schedule.Instructions,
            Status = "Open",
            Priority = "Normal",
            AssignedTo = schedule.AssignedTo,
            DueDate = schedule.NextDueDate,
            EstimatedCost = 0,
            CreatedAt = DateTime.UtcNow,
        };
        _db.WorkOrders.Add(wo);
        await _db.SaveChangesAsync(ct);
        return wo.Id;
    }

    public async Task<Guid> GeneratePurchaseOrder(Guid scheduleId, Guid tenantId, Guid supplierId, string supplierName, DateTime? expectedDate, string? notes, CancellationToken ct)
    {
        var schedule = await _db.Schedules.FindAsync([scheduleId], ct)
            ?? throw new InvalidOperationException("Schedule not found.");

        // If a pending PO already exists, return it rather than creating a duplicate
        if (schedule.PendingPoId.HasValue)
            return schedule.PendingPoId.Value;

        var poId = await _purchasing.CreateOrder(tenantId, new CreatePurchaseOrderRequest(
            SupplierId: supplierId,
            SupplierName: supplierName,
            ExpectedDate: expectedDate,
            Notes: string.IsNullOrWhiteSpace(notes) ? $"Maintenance: {schedule.Title}" : notes,
            Lines: [new CreatePoLineRequest(
                ProductId: Guid.NewGuid(),
                ProductName: $"Maintenance – {schedule.Title}",
                OrderedQty: 1,
                UnitPrice: 0m)]), ct);

        schedule.PendingPoId = poId;
        await _db.SaveChangesAsync(ct);
        return poId;
    }

    private static DateTime AdvanceNextDueDate(DateTime current, string frequency) => frequency switch
    {
        "Daily" => current.AddDays(1),
        "Weekly" => current.AddDays(7),
        "Monthly" => current.AddMonths(1),
        "Quarterly" => current.AddMonths(3),
        "Annual" => current.AddYears(1),
        _ => current.AddMonths(1),
    };


    private static MaintenanceWorkOrderDto ToDto(MaintenanceWorkOrder w) => new(
        w.Id, w.WorkOrderNumber, w.ScheduleId, w.AssetId, w.AssetName,
        w.Title, w.Description,
        w.Status, w.Priority, w.AssignedTo, w.DueDate,
        w.EstimatedCost, w.ActualCost,
        w.CompletedAt, w.Notes, w.CreatedAt);
}
