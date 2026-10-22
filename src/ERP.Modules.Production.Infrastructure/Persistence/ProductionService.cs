using ERP.Modules.Production.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Production.Infrastructure.Persistence;

public class ProductionService : IProductionService
{
    private readonly ProductionDbContext _db;

    public ProductionService(ProductionDbContext db) => _db = db;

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
        return rows.Select(ToDto).ToList();
    }

    public async Task<WorkOrderDto?> GetWorkOrder(Guid id, CancellationToken ct)
    {
        var w = await _db.WorkOrders.AsNoTracking().Include(w => w.Lines).SingleOrDefaultAsync(w => w.Id == id, ct);
        return w is null ? null : ToDto(w);
    }

    public async Task<Guid> CreateWorkOrder(Guid tenantId, CreateWorkOrderRequest request, CancellationToken ct)
    {
        var bom = await _db.Boms.AsNoTracking().Include(b => b.Lines)
            .SingleOrDefaultAsync(b => b.Id == request.BomId, ct)
            ?? throw new InvalidOperationException("BOM not found.");
        var seq = (await _db.WorkOrders.CountAsync(ct)) + 1;
        var woNumber = $"WO-{DateTime.UtcNow:yyyyMMdd}-{seq:D4}";
        var wo = WorkOrder.Create(tenantId, woNumber, bom.Id, bom.BomNumber, bom.ProductName,
            request.PlannedQty, request.PlannedStartDate, request.PlannedEndDate, request.Notes);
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
    }

    public async Task CancelWorkOrder(Guid id, CancellationToken ct)
    {
        var wo = await _db.WorkOrders.FindAsync([id], ct) ?? throw new InvalidOperationException("Work order not found.");
        wo.Cancel();
        await _db.SaveChangesAsync(ct);
    }

    private static BomDto ToDto(BillOfMaterials b)
        => new(b.Id, b.BomNumber, b.ProductId, b.ProductName, b.OutputQty, b.Unit, b.IsActive, b.CreatedAt,
            b.Lines.Select(l => new BomLineDto(l.Id, l.ComponentProductId, l.ComponentName, l.Qty, l.Unit, l.Notes)).ToList());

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

    private static WorkOrderDto ToDto(WorkOrder w)
        => new(w.Id, w.WoNumber, w.BomId, w.BomNumber, w.ProductName, w.PlannedQty, w.ActualQty, w.Status, w.Priority,
            w.PlannedStartDate, w.PlannedEndDate, w.ActualCompletionDate, w.Notes,
            w.LabourCost, w.MaterialCost,
            w.CreatedAt,
            w.Lines.Select(l => new WorkOrderLineDto(l.Id, l.ComponentProductId, l.ComponentName, l.RequiredQty, l.IssuedQty)).ToList());
}
