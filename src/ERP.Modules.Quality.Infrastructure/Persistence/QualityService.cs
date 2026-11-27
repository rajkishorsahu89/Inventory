using ERP.Modules.Quality.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Quality.Infrastructure.Persistence;

public class QualityService : IQualityService
{
    private readonly QualityDbContext _db;

    public QualityService(QualityDbContext db) => _db = db;

    // ── Inspections ───────────────────────────────────────────────────────────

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
        if (request.AqlPlanId.HasValue) { inspection.AqlPlanId = request.AqlPlanId; inspection.LotSize = request.LotSize; }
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

    // ── Corrective Actions ────────────────────────────────────────────────────

    public async Task<IReadOnlyList<CorrectiveActionDto>> GetCorrectiveActions(CancellationToken ct)
    {
        var rows = await _db.CorrectiveActions.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync(ct);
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

    // ── AQL ───────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<AqlPlanDto>> GetAqlPlans(CancellationToken ct)
    {
        var plans = await _db.AqlPlans.AsNoTracking().Include(p => p.Rows)
            .OrderBy(p => p.Name).ToListAsync(ct);
        return plans.Select(p => new AqlPlanDto(p.Id, p.Name, p.AqlLevel,
            p.Rows.OrderBy(r => r.LotSizeMin).Select(r => new AqlSamplingRowDto(r.Id, r.LotSizeMin, r.LotSizeMax, r.SampleSize, r.AcceptNumber, r.RejectNumber)).ToList())).ToList();
    }

    public async Task<Guid> CreateAqlPlan(Guid tenantId, CreateAqlPlanRequest request, CancellationToken ct)
    {
        var plan = AqlSamplingPlan.Create(tenantId, request.Name.Trim(), request.AqlLevel.Trim());
        foreach (var r in request.Rows)
            plan.Rows.Add(AqlSamplingRow.Create(tenantId, plan.Id, r.LotSizeMin, r.LotSizeMax, r.SampleSize, r.AcceptNumber, r.RejectNumber));
        _db.AqlPlans.Add(plan);
        await _db.SaveChangesAsync(ct);
        return plan.Id;
    }

    public async Task DeleteAqlPlan(Guid id, CancellationToken ct)
    {
        var plan = await _db.AqlPlans.FindAsync([id], ct);
        if (plan is null) return;
        _db.AqlPlans.Remove(plan);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<AqlEvaluationResult> EvaluateAql(Guid inspectionId, AqlEvaluateRequest request, CancellationToken ct)
    {
        var inspection = await _db.Inspections.FindAsync([inspectionId], ct)
            ?? throw new InvalidOperationException("Inspection not found.");
        var plan = await _db.AqlPlans.Include(p => p.Rows)
            .SingleOrDefaultAsync(p => p.Id == request.PlanId, ct)
            ?? throw new InvalidOperationException("AQL plan not found.");

        var row = plan.Rows.OrderBy(r => r.LotSizeMin)
            .FirstOrDefault(r => request.LotSize >= r.LotSizeMin && request.LotSize <= r.LotSizeMax)
            ?? plan.Rows.OrderByDescending(r => r.LotSizeMin).First();

        var decision = request.DefectsFound <= row.AcceptNumber ? "Accept" : "Reject";
        inspection.AqlPlanId = request.PlanId;
        inspection.LotSize = request.LotSize;
        inspection.SampleSize = row.SampleSize;
        inspection.DefectsFound = request.DefectsFound;
        inspection.AqlDecision = decision;
        await _db.SaveChangesAsync(ct);
        return new AqlEvaluationResult(row.SampleSize, row.AcceptNumber, row.RejectNumber, decision);
    }

    // ── Templates ─────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<InspectionTemplateDto>> GetTemplates(CancellationToken ct)
    {
        var templates = await _db.Templates.AsNoTracking().Include(t => t.Lines)
            .OrderBy(t => t.Name).ToListAsync(ct);
        return templates.Select(ToTemplateDto).ToList();
    }

    public async Task<Guid> CreateTemplate(Guid tenantId, CreateTemplateRequest request, CancellationToken ct)
    {
        var template = InspectionTemplate.Create(tenantId, request.Name.Trim());
        template.ProductId = request.ProductId; template.ProductName = request.ProductName?.Trim();
        template.SupplierId = request.SupplierId; template.SupplierName = request.SupplierName?.Trim();
        template.Instructions = request.Instructions?.Trim();
        foreach (var l in request.Lines)
            template.Lines.Add(InspectionTemplateLine.Create(tenantId, template.Id, l.CheckPoint.Trim(), l.Criteria?.Trim(), l.SortOrder));
        _db.Templates.Add(template);
        await _db.SaveChangesAsync(ct);
        return template.Id;
    }

    public async Task UpdateTemplate(Guid id, CreateTemplateRequest request, CancellationToken ct)
    {
        var template = await _db.Templates.Include(t => t.Lines).SingleOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new InvalidOperationException("Template not found.");
        template.Name = request.Name.Trim();
        template.ProductId = request.ProductId; template.ProductName = request.ProductName?.Trim();
        template.SupplierId = request.SupplierId; template.SupplierName = request.SupplierName?.Trim();
        template.Instructions = request.Instructions?.Trim();
        template.Lines.Clear();
        foreach (var l in request.Lines)
            template.Lines.Add(InspectionTemplateLine.Create(template.TenantId, id, l.CheckPoint.Trim(), l.Criteria?.Trim(), l.SortOrder));
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteTemplate(Guid id, CancellationToken ct)
    {
        var template = await _db.Templates.FindAsync([id], ct);
        if (template is null) return;
        _db.Templates.Remove(template);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ApplyTemplate(Guid inspectionId, Guid templateId, CancellationToken ct)
    {
        var inspection = await _db.Inspections.Include(i => i.Lines)
            .SingleOrDefaultAsync(i => i.Id == inspectionId, ct)
            ?? throw new InvalidOperationException("Inspection not found.");
        var template = await _db.Templates.Include(t => t.Lines)
            .SingleOrDefaultAsync(t => t.Id == templateId, ct)
            ?? throw new InvalidOperationException("Template not found.");

        foreach (var tl in template.Lines.OrderBy(l => l.SortOrder))
            inspection.AddLine(tl.Id, tl.CheckPoint, 1);
        await _db.SaveChangesAsync(ct);
    }

    // ── NCR ───────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<NcrDto>> GetNcrs(CancellationToken ct)
    {
        var rows = await _db.Ncrs.AsNoTracking().OrderByDescending(n => n.CreatedAt).ToListAsync(ct);
        return rows.Select(ToNcrDto).ToList();
    }

    public async Task<Guid> CreateNcr(Guid tenantId, CreateNcrRequest request, CancellationToken ct)
    {
        var seq = await _db.Ncrs.CountAsync(ct) + 1;
        var ncr = NonConformanceReport.Create(tenantId, $"NCR-{seq:D4}", request.Source.Trim(), request.Title.Trim());
        ncr.Description = request.Description?.Trim();
        ncr.InspectionId = request.InspectionId;
        ncr.ProductName = request.ProductName?.Trim();
        ncr.Disposition = request.Disposition.Trim();
        ncr.AssignedTo = request.AssignedTo?.Trim();
        ncr.DueDate = request.DueDate;
        _db.Ncrs.Add(ncr);
        await _db.SaveChangesAsync(ct);
        return ncr.Id;
    }

    public async Task UpdateNcr(Guid id, UpdateNcrRequest request, CancellationToken ct)
    {
        var ncr = await _db.Ncrs.FindAsync([id], ct) ?? throw new InvalidOperationException("NCR not found.");
        ncr.Source = request.Source.Trim();
        ncr.Title = request.Title.Trim();
        ncr.Description = request.Description?.Trim();
        ncr.ProductName = request.ProductName?.Trim();
        ncr.Disposition = request.Disposition.Trim();
        ncr.Status = request.Status;
        ncr.AssignedTo = request.AssignedTo?.Trim();
        ncr.DueDate = request.DueDate;
        await _db.SaveChangesAsync(ct);
    }

    public async Task CloseNcr(Guid id, string? closingNotes, CancellationToken ct)
    {
        var ncr = await _db.Ncrs.FindAsync([id], ct) ?? throw new InvalidOperationException("NCR not found.");
        ncr.Status = "Closed";
        ncr.ClosingNotes = closingNotes?.Trim();
        ncr.ClosedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteNcr(Guid id, CancellationToken ct)
    {
        var ncr = await _db.Ncrs.FindAsync([id], ct);
        if (ncr is null) return;
        _db.Ncrs.Remove(ncr);
        await _db.SaveChangesAsync(ct);
    }

    // ── Metrics ───────────────────────────────────────────────────────────────

    public async Task<QualityMetricsDto> GetMetrics(int year, CancellationToken ct)
    {
        var allInspections = await _db.Inspections.AsNoTracking().Include(i => i.Lines).ToListAsync(ct);
        var yearInspections = allInspections.Where(i => (i.InspectedAt ?? i.CreatedAt).Year == year).ToList();

        var passed = yearInspections.Count(i => i.Status == "Passed");
        var failed = yearInspections.Count(i => i.Status == "Failed");
        var pending = yearInspections.Count(i => i.Status == "Pending");
        var total = yearInspections.Count;
        var closed = passed + failed;
        var passRate = closed > 0 ? Math.Round((decimal)passed / closed * 100, 1) : 0m;
        var firstPassYield = closed > 0 ? Math.Round((decimal)passed / closed * 100, 1) : 0m;

        var allNcrs = await _db.Ncrs.AsNoTracking().ToListAsync(ct);
        var openNcrs = allNcrs.Count(n => n.Status != "Closed");

        var allCas = await _db.CorrectiveActions.AsNoTracking().ToListAsync(ct);
        var openCas = allCas.Count(c => c.Status != "Closed");
        var now = DateTime.UtcNow;
        var overdueCas = allCas.Count(c => c.Status != "Closed" && c.DueDate.HasValue && c.DueDate < now);

        var monthNames = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        var byMonth = Enumerable.Range(1, 12).Select(m =>
        {
            var mi = yearInspections.Where(i => (i.InspectedAt ?? i.CreatedAt).Month == m).ToList();
            return new MonthlyQualityRow(m, monthNames[m - 1], mi.Count, mi.Count(i => i.Status == "Passed"), mi.Count(i => i.Status == "Failed"));
        }).ToList();

        // Supplier rows from GRN inspections
        var grnInspections = yearInspections.Where(i => i.ReferenceType == "GRN").ToList();
        var supplierRows = grnInspections
            .GroupBy(i => i.ReferenceId?.ToString() ?? "Unknown")
            .Select(g =>
            {
                var t = g.Count(); var p = g.Count(i => i.Status == "Passed");
                return new SupplierQualityRow($"GRN-{g.Key[..Math.Min(8, g.Key.Length)]}", t, p, t > 0 ? Math.Round((decimal)p / t * 100, 1) : 0);
            }).ToList();

        // Top failing products
        var lineMap = new Dictionary<string, (string Name, int Total, int Failed)>();
        foreach (var i in yearInspections)
            foreach (var l in i.Lines)
            {
                var key = l.ProductName;
                lineMap.TryGetValue(key, out var e);
                lineMap[key] = (l.ProductName, e.Total + 1, e.Failed + (l.Result == "Fail" ? 1 : 0));
            }
        var topFailing = lineMap.Values
            .Where(x => x.Failed > 0)
            .OrderByDescending(x => x.Failed)
            .Take(10)
            .Select(x => new ProductQualityRow(x.Name, x.Total, x.Failed, x.Total > 0 ? Math.Round((decimal)x.Failed / x.Total * 100, 1) : 0))
            .ToList();

        return new QualityMetricsDto(total, passed, failed, pending, passRate, firstPassYield,
            allNcrs.Count, openNcrs, allCas.Count, openCas, overdueCas,
            byMonth, supplierRows, topFailing);
    }

    // ── Documents ─────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<QualityDocumentDto>> GetDocuments(string? type, string? status, CancellationToken ct)
    {
        var q = _db.Documents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(d => d.DocType == type);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(d => d.Status == status);
        var rows = await q.OrderBy(d => d.DocType).ThenBy(d => d.DocNumber).ToListAsync(ct);
        return rows.Select(ToDocDto).ToList();
    }

    public async Task<QualityDocumentDto?> GetDocument(Guid id, CancellationToken ct)
    {
        var d = await _db.Documents.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, ct);
        return d is null ? null : ToDocDto(d);
    }

    public async Task<Guid> CreateDocument(Guid tenantId, CreateDocumentRequest request, CancellationToken ct)
    {
        var prefix = request.DocType.ToUpper() switch
        {
            "SOP" => "SOP", "ISO" => "ISO", "WORKINSTRUCTION" => "WI", "POLICY" => "POL", "FORM" => "FORM",
            _ => request.DocType.ToUpper()[..Math.Min(4, request.DocType.Length)],
        };
        var count = await _db.Documents.CountAsync(d => d.DocType == request.DocType, ct) + 1;
        var doc = QualityDocument.Create(tenantId, $"{prefix}-{count:D3}", request.Title.Trim(), request.DocType, request.Revision);
        doc.EffectiveDate = request.EffectiveDate; doc.ReviewDate = request.ReviewDate;
        doc.ApprovedBy = request.ApprovedBy?.Trim();
        doc.Content = request.Content; doc.FilePath = request.FilePath?.Trim();
        _db.Documents.Add(doc);
        await _db.SaveChangesAsync(ct);
        return doc.Id;
    }

    public async Task UpdateDocument(Guid id, UpdateDocumentRequest request, CancellationToken ct)
    {
        var doc = await _db.Documents.FindAsync([id], ct) ?? throw new InvalidOperationException("Document not found.");
        doc.Title = request.Title.Trim(); doc.DocType = request.DocType; doc.Revision = request.Revision;
        doc.Status = request.Status;
        doc.EffectiveDate = request.EffectiveDate; doc.ReviewDate = request.ReviewDate;
        doc.ApprovedBy = request.ApprovedBy?.Trim();
        doc.Content = request.Content; doc.FilePath = request.FilePath?.Trim();
        doc.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ChangeDocumentStatus(Guid id, string status, CancellationToken ct)
    {
        var doc = await _db.Documents.FindAsync([id], ct) ?? throw new InvalidOperationException("Document not found.");
        doc.Status = status; doc.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteDocument(Guid id, CancellationToken ct)
    {
        var doc = await _db.Documents.FindAsync([id], ct);
        if (doc is null) return;
        _db.Documents.Remove(doc);
        await _db.SaveChangesAsync(ct);
    }

    // ── Mappers ───────────────────────────────────────────────────────────────

    private static CorrectiveActionDto ToCaDto(CorrectiveAction c)
        => new(c.Id, c.InspectionId, c.Title, c.Description, c.AssignedTo, c.DueDate, c.Status, c.CreatedAt, c.ClosedAt, c.ClosingNotes);

    private static QualityInspectionDto ToDto(QualityInspection i)
        => new(i.Id, i.ReferenceType, i.ReferenceId, i.InspectorName, i.Status, i.CreatedAt, i.InspectedAt, i.Notes,
            i.Lines.Select(l => new QualityLineDto(l.Id, l.ProductId, l.ProductName, l.Qty, l.Result, l.Notes)).ToList(),
            i.AqlPlanId, i.LotSize, i.SampleSize, i.DefectsFound, i.AqlDecision);

    private static InspectionTemplateDto ToTemplateDto(InspectionTemplate t)
        => new(t.Id, t.Name, t.ProductId, t.ProductName, t.SupplierId, t.SupplierName, t.Instructions,
            t.Lines.OrderBy(l => l.SortOrder).Select(l => new InspectionTemplateLineDto(l.Id, l.CheckPoint, l.Criteria, l.SortOrder)).ToList(),
            t.CreatedAt);

    private static NcrDto ToNcrDto(NonConformanceReport n)
        => new(n.Id, n.NcrNumber, n.Source, n.Title, n.Description, n.InspectionId, n.ProductName,
            n.Disposition, n.Status, n.AssignedTo, n.DueDate, n.ClosingNotes, n.ClosedAt, n.CreatedAt);

    private static QualityDocumentDto ToDocDto(QualityDocument d)
        => new(d.Id, d.DocNumber, d.Title, d.DocType, d.Revision, d.Status, d.EffectiveDate, d.ReviewDate,
            d.ApprovedBy, d.Content, d.FilePath, d.CreatedAt, d.UpdatedAt);
}
