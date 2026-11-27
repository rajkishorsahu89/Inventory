using ERP.Modules.Inventory.Application;
using ERP.Modules.Production.Application;
using ERP.Modules.Quality.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Production.Infrastructure.Persistence;

public class ProductionService : IProductionService
{
    private readonly ProductionDbContext _db;
    private readonly IInventoryService _inventory;
    private readonly IQualityService _quality;

    public ProductionService(ProductionDbContext db, IInventoryService inventory, IQualityService quality)
    {
        _db = db;
        _inventory = inventory;
        _quality = quality;
    }

    // --- BOMs ---

    public async Task<IReadOnlyList<BomDto>> GetBoms(CancellationToken ct)
    {
        var rows = await _db.Boms.AsNoTracking().Include(b => b.Lines)
            .OrderByDescending(b => b.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<BomDto?> GetBom(Guid id, CancellationToken ct)
    {
        var b = await _db.Boms.AsNoTracking().Include(b => b.Lines).SingleOrDefaultAsync(b => b.Id == id, ct);
        return b is null ? null : ToDto(b);
    }

    public async Task<Guid> CreateBom(Guid tenantId, CreateBomRequest request, CancellationToken ct)
    {
        var seq = (await _db.Boms.CountAsync(ct)) + 1;
        var bomNumber = $"BOM-{seq:D4}";
        var bom = BillOfMaterials.Create(tenantId, bomNumber, request.ProductId, request.ProductName, request.OutputQty, request.Unit);
        foreach (var l in request.Lines)
            bom.AddLine(l.ComponentProductId, l.ComponentName, l.Qty, l.Unit, l.Notes);
        _db.Boms.Add(bom);
        await _db.SaveChangesAsync(ct);
        return bom.Id;
    }

    public async Task UpdateBom(Guid id, UpdateBomRequest request, CancellationToken ct)
    {
        var bom = await _db.Boms.Include(b => b.Lines).SingleOrDefaultAsync(b => b.Id == id, ct)
            ?? throw new InvalidOperationException("BOM not found.");
        bom.Update(request.ProductId, request.ProductName, request.OutputQty, request.Unit);
        bom.ClearLines();
        foreach (var l in request.Lines)
            bom.AddLine(l.ComponentProductId, l.ComponentName, l.Qty, l.Unit, l.Notes);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleBom(Guid id, CancellationToken ct)
    {
        var bom = await _db.Boms.FindAsync([id], ct) ?? throw new InvalidOperationException("BOM not found.");
        bom.Toggle();
        await _db.SaveChangesAsync(ct);
    }

    // --- Work Orders ---

    public async Task<IReadOnlyList<WorkOrderDto>> GetWorkOrders(CancellationToken ct)
    {
        var rows = await _db.WorkOrders.AsNoTracking().Include(w => w.Lines)
            .OrderByDescending(w => w.CreatedAt).ToListAsync(ct);
        var ids = rows.Select(w => w.Id).ToList();
        var ops = await _db.WorkOrderOperations.AsNoTracking().Where(o => ids.Contains(o.WorkOrderId)).ToListAsync(ct);
        var scraps = await _db.WorkOrderScraps.AsNoTracking().Where(s => ids.Contains(s.WorkOrderId)).ToListAsync(ct);
        return rows.Select(w => ToDto(w,
            ops.Where(o => o.WorkOrderId == w.Id).ToList(),
            scraps.Where(s => s.WorkOrderId == w.Id).ToList())).ToList();
    }

    public async Task<WorkOrderDto?> GetWorkOrder(Guid id, CancellationToken ct)
    {
        var w = await _db.WorkOrders.AsNoTracking().Include(w => w.Lines).SingleOrDefaultAsync(w => w.Id == id, ct);
        if (w is null) return null;
        var ops = await _db.WorkOrderOperations.AsNoTracking().Where(o => o.WorkOrderId == id).OrderBy(o => o.Sequence).ToListAsync(ct);
        var scraps = await _db.WorkOrderScraps.AsNoTracking().Where(s => s.WorkOrderId == id).OrderByDescending(s => s.RecordedAt).ToListAsync(ct);
        return ToDto(w, ops, scraps);
    }

    public async Task<Guid> CreateWorkOrder(Guid tenantId, CreateWorkOrderRequest request, CancellationToken ct)
    {
        var bom = await _db.Boms.AsNoTracking().Include(b => b.Lines)
            .SingleOrDefaultAsync(b => b.Id == request.BomId, ct)
            ?? throw new InvalidOperationException("BOM not found.");
        var seq = (await _db.WorkOrders.CountAsync(ct)) + 1;
        var woNumber = $"WO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var wo = WorkOrder.Create(tenantId, woNumber, bom.Id, bom.BomNumber, bom.ProductName,
            request.PlannedQty, request.PlannedStartDate, request.PlannedEndDate, request.Notes,
            request.IsSubcontracted, request.SubcontractorName, request.SubcontractPORef);
        wo.SetPriority(request.Priority);
        foreach (var l in bom.Lines)
            wo.AddLine(l.ComponentProductId, l.ComponentName, l.Qty * request.PlannedQty / bom.OutputQty);
        _db.WorkOrders.Add(wo);
        await _db.SaveChangesAsync(ct);
        return wo.Id;
    }

    public async Task StartWorkOrder(Guid id, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Work order not found.");
        wo.Start();
        await _db.SaveChangesAsync(ct);
    }

    public async Task HoldWorkOrder(Guid id, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Work order not found.");
        wo.Hold();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ResumeWorkOrder(Guid id, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Work order not found.");
        wo.Resume();
        await _db.SaveChangesAsync(ct);
    }

    public async Task CompleteWorkOrder(Guid id, CompleteWorkOrderRequest request, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.Include(w => w.Lines).SingleOrDefaultAsync(w => w.Id == id, ct)
            ?? throw new InvalidOperationException("Work order not found.");
        wo.Complete(request.ActualQty);
        await _db.SaveChangesAsync(ct);

        // Auto-trigger quality inspection on WO complete
        try
        {
            var qty = (int)request.ActualQty;
            var lines = new List<CreateQualityLineRequest>
            {
                new(wo.BomId, wo.ProductName, qty),
            };
            await _quality.CreateInspection(wo.TenantId, new CreateInspectionRequest(
                "WO", wo.Id, wo.ProductName, $"Auto-generated from WO {wo.WoNumber}", lines), ct);
        }
        catch { /* quality trigger must never block production */ }
    }

    public async Task CancelWorkOrder(Guid id, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Work order not found.");
        wo.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateWorkOrderCosts(Guid id, UpdateWorkOrderCostsRequest request, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Work order not found.");
        wo.UpdateCosts(request.LabourCost, request.MaterialCost);
        await _db.SaveChangesAsync(ct);
    }

    public async Task IssueMaterials(Guid woId, IssueWorkOrderMaterialsRequest request, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.Include(w => w.Lines).SingleOrDefaultAsync(w => w.Id == woId, ct)
            ?? throw new InvalidOperationException("Work order not found.");
        var line = wo.Lines.FirstOrDefault(l => l.Id == request.LineId)
            ?? throw new InvalidOperationException("Line not found.");
        line.Issue(request.Qty);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateWorkOrderProgress(Guid id, UpdateWorkOrderProgressRequest request, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Work order not found.");
        wo.UpdateProgress(request.ProgressPct);
        await _db.SaveChangesAsync(ct);
    }

    // --- Work Centers ---

    public async Task<IReadOnlyList<WorkCenterDto>> GetWorkCenters(CancellationToken ct)
    {
        var rows = await _db.WorkCenters.AsNoTracking().OrderBy(w => w.Name).ToListAsync(ct);
        return rows.Select(w => new WorkCenterDto(w.Id, w.Name, w.Description, w.Capacity, w.IsActive, w.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateWorkCenter(Guid tenantId, CreateWorkCenterRequest request, CancellationToken ct)
    {
        var wc = WorkCenter.Create(tenantId, request.Name, request.Description, request.Capacity);
        _db.WorkCenters.Add(wc);
        await _db.SaveChangesAsync(ct);
        return wc.Id;
    }

    public async Task UpdateWorkCenter(Guid id, CreateWorkCenterRequest request, CancellationToken ct)
    {
        var wc = await _db.WorkCenters.FindAsync([id], ct) ?? throw new InvalidOperationException("Work center not found.");
        wc.Update(request.Name, request.Description, request.Capacity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleWorkCenter(Guid id, CancellationToken ct)
    {
        var wc = await _db.WorkCenters.FindAsync([id], ct) ?? throw new InvalidOperationException("Work center not found.");
        wc.Toggle();
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteWorkCenter(Guid id, CancellationToken ct)
    {
        var wc = await _db.WorkCenters.FindAsync([id], ct) ?? throw new InvalidOperationException("Work center not found.");
        _db.WorkCenters.Remove(wc);
        await _db.SaveChangesAsync(ct);
    }

    // --- Operations ---

    public async Task<IReadOnlyList<WorkOrderOperationDto>> GetWorkOrderOperations(Guid woId, CancellationToken ct)
    {
        var ops = await _db.WorkOrderOperations.AsNoTracking()
            .Where(o => o.WorkOrderId == woId).OrderBy(o => o.Sequence).ToListAsync(ct);
        return ops.Select(ToOpDto).ToList();
    }

    public async Task<Guid> AddWorkOrderOperation(Guid woId, Guid tenantId, AddWorkOrderOperationRequest request, CancellationToken ct)
    {
        var wc = await _db.WorkCenters.FindAsync([request.WorkCenterId], ct) ?? throw new InvalidOperationException("Work center not found.");
        var op = WorkOrderOperation.Create(tenantId, woId, wc.Id, wc.Name, request.OperationName, request.PlannedDurationHrs, request.Sequence);
        _db.WorkOrderOperations.Add(op);
        await _db.SaveChangesAsync(ct);
        return op.Id;
    }

    public async Task CompleteWorkOrderOperation(Guid woId, Guid operationId, CompleteOperationRequest request, CancellationToken ct)
    {
        var op = await _db.WorkOrderOperations.SingleOrDefaultAsync(o => o.Id == operationId && o.WorkOrderId == woId, ct)
            ?? throw new InvalidOperationException("Operation not found.");
        op.Complete(request.ActualDurationHrs);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteWorkOrderOperation(Guid woId, Guid operationId, CancellationToken ct)
    {
        var op = await _db.WorkOrderOperations.SingleOrDefaultAsync(o => o.Id == operationId && o.WorkOrderId == woId, ct)
            ?? throw new InvalidOperationException("Operation not found.");
        _db.WorkOrderOperations.Remove(op);
        await _db.SaveChangesAsync(ct);
    }

    // --- Scrap / Rework ---

    public async Task<IReadOnlyList<WorkOrderScrapDto>> GetWorkOrderScraps(Guid woId, CancellationToken ct)
    {
        var rows = await _db.WorkOrderScraps.AsNoTracking()
            .Where(s => s.WorkOrderId == woId).OrderByDescending(s => s.RecordedAt).ToListAsync(ct);
        return rows.Select(s => new WorkOrderScrapDto(s.Id, s.ProductId, s.ProductName, s.Qty, s.Reason, s.IsRework, s.RecordedAt)).ToList();
    }

    public async Task RecordScrap(Guid woId, Guid tenantId, RecordScrapRequest request, CancellationToken ct)
    {
        var scrap = WorkOrderScrap.Create(tenantId, woId, request.ProductId, request.ProductName, request.Qty, request.Reason, request.IsRework);
        _db.WorkOrderScraps.Add(scrap);
        await _db.SaveChangesAsync(ct);
    }

    // --- MRP ---

    public async Task<IReadOnlyList<MrpSuggestionDto>> RunMrp(Guid tenantId, CancellationToken ct)
    {
        var activeBoms = await _db.Boms.AsNoTracking().Where(b => b.IsActive).ToListAsync(ct);
        var products = await _inventory.GetAll(ct);
        var productMap = products.ToDictionary(p => p.Id);

        var suggestions = new List<MrpSuggestionDto>();
        foreach (var bom in activeBoms)
        {
            if (!productMap.TryGetValue(bom.ProductId, out var product)) continue;
            if (product.CurrentStock <= (product.ReorderLevel > 0 ? product.ReorderLevel : 0))
            {
                var suggestedQty = Math.Max(bom.OutputQty, (decimal)(product.ReorderLevel > 0 ? product.ReorderLevel * 2 : bom.OutputQty));
                var reason = product.CurrentStock <= 0 ? "Zero stock" : $"Below reorder level ({product.ReorderLevel})";
                suggestions.Add(new MrpSuggestionDto(bom.Id, bom.BomNumber, bom.ProductId, bom.ProductName, suggestedQty, product.CurrentStock, reason));
            }
        }

        return suggestions.OrderBy(s => s.CurrentStock).ToList();
    }

    // --- Capacity ---

    public async Task<IReadOnlyList<WorkCenterUtilisationDto>> GetCapacityReport(CancellationToken ct)
    {
        var workCenters = await _db.WorkCenters.AsNoTracking().Where(w => w.IsActive).ToListAsync(ct);
        var ops = await _db.WorkOrderOperations.AsNoTracking().ToListAsync(ct);

        return workCenters.Select(wc =>
        {
            var wcOps = ops.Where(o => o.WorkCenterId == wc.Id).ToList();
            var plannedHrs = wcOps.Sum(o => o.PlannedDurationHrs);
            var actualHrs = wcOps.Where(o => o.ActualDurationHrs.HasValue).Sum(o => o.ActualDurationHrs!.Value);
            var utilisationPct = plannedHrs > 0 ? Math.Round(actualHrs / plannedHrs * 100, 1) : 0;
            return new WorkCenterUtilisationDto(wc.Id, wc.Name, wc.Capacity, plannedHrs, actualHrs, utilisationPct);
        }).ToList();
    }

    // --- Mappers ---

    private static BomDto ToDto(BillOfMaterials b)
        => new(b.Id, b.BomNumber, b.ProductId, b.ProductName, b.OutputQty, b.Unit, b.IsActive, b.CreatedAt,
            b.Lines.Select(l => new BomLineDto(l.Id, l.ComponentProductId, l.ComponentName, l.Qty, l.Unit, l.Notes)).ToList());

    private static WorkOrderOperationDto ToOpDto(WorkOrderOperation o)
        => new(o.Id, o.WorkCenterId, o.WorkCenterName, o.OperationName, o.PlannedDurationHrs, o.ActualDurationHrs, o.Sequence, o.Status);

    private static WorkOrderDto ToDto(WorkOrder w, List<WorkOrderOperation> ops, List<WorkOrderScrap> scraps)
        => new(w.Id, w.WoNumber, w.BomId, w.BomNumber, w.ProductName, w.PlannedQty, w.ActualQty, w.Status, w.Priority,
            w.PlannedStartDate, w.PlannedEndDate, w.ActualCompletionDate, w.Notes,
            w.LabourCost, w.MaterialCost,
            w.IsSubcontracted, w.SubcontractorName, w.SubcontractPORef,
            w.ProgressPct,
            w.CreatedAt,
            w.Lines.Select(l => new WorkOrderLineDto(l.Id, l.ComponentProductId, l.ComponentName, l.RequiredQty, l.IssuedQty)).ToList(),
            ops.Select(ToOpDto).ToList(),
            scraps.Select(s => new WorkOrderScrapDto(s.Id, s.ProductId, s.ProductName, s.Qty, s.Reason, s.IsRework, s.RecordedAt)).ToList());
}
