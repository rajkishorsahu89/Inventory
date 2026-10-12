using ERP.Modules.Quality.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Quality.Infrastructure.Persistence;

public class QualityService : IQualityService
{
    private readonly QualityDbContext _db;

    public QualityService(QualityDbContext db) => _db = db;

    public async Task<IReadOnlyList<QualityInspectionDto>> GetInspections(CancellationToken ct)
    {
        var rows = await _db.Inspections.AsNoTracking().Include(i => i.Lines)
            .OrderByDescending(i => i.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<QualityInspectionDto?> GetInspection(Guid id, CancellationToken ct)
    {
        var i = await _db.Inspections.AsNoTracking().Include(i => i.Lines).SingleOrDefaultAsync(i => i.Id == id, ct);
        return i is null ? null : ToDto(i);
    }

    public async Task<Guid> CreateInspection(Guid tenantId, CreateInspectionRequest request, CancellationToken ct)
    {
        var inspection = QualityInspection.Create(tenantId, request.ReferenceType, request.ReferenceId, request.InspectorName, request.Notes);
        foreach (var l in request.Lines)
            inspection.AddLine(l.ProductId, l.ProductName, l.Qty);
        _db.Inspections.Add(inspection);
        await _db.SaveChangesAsync(ct);
        return inspection.Id;
    }

    public async Task CloseInspection(Guid id, CloseInspectionRequest request, CancellationToken ct)
    {
        var inspection = await _db.Inspections.Include(i => i.Lines).SingleOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new InvalidOperationException("Inspection not found.");
        foreach (var lr in request.LineResults)
        {
            var line = inspection.Lines.FirstOrDefault(l => l.Id == lr.LineId);
            line?.SetResult(lr.Result, lr.Notes);
        }
        inspection.Close(request.OverallResult);
        await _db.SaveChangesAsync(ct);
    }

    // Corrective Actions
    public async Task<IReadOnlyList<CorrectiveActionDto>> GetCorrectiveActions(CancellationToken ct)
    {
        var rows = await _db.CorrectiveActions.AsNoTracking()
            .OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
        return rows.Select(ToCaDto).ToList();
    }

    public async Task<Guid> CreateCorrectiveAction(Guid tenantId, CreateCorrectiveActionRequest request, CancellationToken ct)
    {
        var ca = CorrectiveAction.Create(tenantId, request.InspectionId, request.Title, request.Description, request.AssignedTo, request.DueDate);
        _db.CorrectiveActions.Add(ca);
        await _db.SaveChangesAsync(ct);
        return ca.Id;
    }

    public async Task UpdateCorrectiveAction(Guid id, UpdateCorrectiveActionRequest request, CancellationToken ct)
    {
        var ca = await _db.CorrectiveActions.FindAsync([id], ct) ?? throw new InvalidOperationException("Corrective action not found.");
        ca.Update(request.Title, request.Description, request.AssignedTo, request.DueDate, request.Status);
        await _db.SaveChangesAsync(ct);
    }

    public async Task CloseCorrectiveAction(Guid id, CloseCorrectiveActionRequest request, CancellationToken ct)
    {
        var ca = await _db.CorrectiveActions.FindAsync([id], ct) ?? throw new InvalidOperationException("Corrective action not found.");
        ca.Close(request.ClosingNotes);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteCorrectiveAction(Guid id, CancellationToken ct)
    {
        var ca = await _db.CorrectiveActions.FindAsync([id], ct);
        if (ca is null) return;
        _db.CorrectiveActions.Remove(ca);
        await _db.SaveChangesAsync(ct);
    }

    private static CorrectiveActionDto ToCaDto(CorrectiveAction c)
        => new(c.Id, c.InspectionId, c.Title, c.Description, c.AssignedTo, c.DueDate, c.Status, c.CreatedAt, c.ClosedAt, c.ClosingNotes);

    private static QualityInspectionDto ToDto(QualityInspection i)
        => new(i.Id, i.ReferenceType, i.ReferenceId, i.InspectorName, i.Status, i.CreatedAt, i.InspectedAt, i.Notes,
            i.Lines.Select(l => new QualityLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.Result, l.Notes)).ToList());
}
