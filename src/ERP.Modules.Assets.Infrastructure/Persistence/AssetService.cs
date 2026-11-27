using ERP.Modules.Assets.Application;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Assets.Infrastructure.Persistence;

public class AssetService : IAssetService
{
    private readonly AssetsDbContext _db;

    public AssetService(AssetsDbContext db) => _db = db;

    public async Task<IReadOnlyList<AssetDto>> GetAssets(CancellationToken ct)
    {
        var assets = await _db.Assets.AsNoTracking().OrderBy(a => a.AssetCode).ToListAsync(ct);
        return assets.Select(ToDto).ToList();
    }

    public async Task<AssetDto?> GetAsset(Guid id, CancellationToken ct)
    {
        var a = await _db.Assets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, ct);
        return a is null ? null : ToDto(a);
    }

    public async Task<Guid> CreateAsset(Guid tenantId, CreateAssetRequest request, CancellationToken ct)
    {
        var count = await _db.Assets.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId, ct);
        var assetCode = $"ASSET-{(count + 1):D4}";

        var asset = Asset.Create(
            tenantId, assetCode, request.Name, request.Category,
            request.PurchaseDate, request.PurchaseCost, request.UsefulLifeYears,
            request.DepreciationMethod, request.Location, request.AssignedTo, request.Notes,
            request.WarrantyExpiry, request.InsurancePolicyNumber, request.InsuranceExpiry, request.HrAssetId);

        _db.Assets.Add(asset);

        // Record initial assignment history if assigned
        if (!string.IsNullOrWhiteSpace(request.AssignedTo))
        {
            var history = AssetAssignmentHistory.Create(tenantId, asset.Id, request.AssignedTo, DateTime.UtcNow);
            _db.AssetAssignmentHistories.Add(history);
        }

        await _db.SaveChangesAsync(ct);
        return asset.Id;
    }

    public async Task UpdateAsset(Guid id, UpdateAssetRequest request, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Asset not found.");

        var previousAssignee = asset.AssignedTo;

        asset.Update(
            request.Name, request.Category, request.PurchaseDate, request.PurchaseCost,
            request.UsefulLifeYears, request.DepreciationMethod, request.Location,
            request.AssignedTo, request.Status, request.Notes,
            request.WarrantyExpiry, request.InsurancePolicyNumber, request.InsuranceExpiry, request.HrAssetId);

        // Track assignment changes
        var newAssignee = request.AssignedTo?.Trim();
        if (previousAssignee != newAssignee)
        {
            var current = await _db.AssetAssignmentHistories
                .Where(h => h.AssetId == id && h.ReturnedAt == null)
                .FirstOrDefaultAsync(ct);
            current?.Close(DateTime.UtcNow);

            if (!string.IsNullOrWhiteSpace(newAssignee))
            {
                var history = AssetAssignmentHistory.Create(asset.TenantId, id, newAssignee, DateTime.UtcNow);
                _db.AssetAssignmentHistories.Add(history);
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DisposeAsset(Guid id, DisposeAssetRequest request, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Asset not found.");
        asset.Dispose(request.DisposedAt, request.Proceeds, request.Reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task RevalueAsset(Guid id, RevalueAssetRequest request, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Asset not found.");
        asset.Revalue(request.NewValue);
        await _db.SaveChangesAsync(ct);
    }

    public async Task RecordDepreciation(Guid id, RecordDepreciationRequest request, CancellationToken ct)
    {
        var asset = await _db.Assets.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Asset not found.");

        asset.ApplyDepreciation(request.Amount);

        var depreciation = AssetDepreciation.Create(
            asset.TenantId, id, request.PeriodYear, request.PeriodMonth,
            request.Amount, asset.CurrentValue, request.Notes);

        _db.AssetDepreciations.Add(depreciation);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<AssetDepreciationDto>> GetDepreciations(Guid assetId, CancellationToken ct)
    {
        var rows = await _db.AssetDepreciations.AsNoTracking()
            .Where(d => d.AssetId == assetId)
            .OrderByDescending(d => d.PeriodYear).ThenByDescending(d => d.PeriodMonth)
            .ToListAsync(ct);
        return rows.Select(d => new AssetDepreciationDto(
            d.Id, d.AssetId, d.PeriodYear, d.PeriodMonth, d.Amount, d.ClosingValue, d.Notes, d.RecordedAt)).ToList();
    }

    public async Task<int> GetDepreciationPendingCount(int periodYear, int periodMonth, CancellationToken ct)
    {
        var processedIds = await _db.AssetDepreciations
            .Where(d => d.PeriodYear == periodYear && d.PeriodMonth == periodMonth)
            .Select(d => d.AssetId)
            .Distinct()
            .ToListAsync(ct);
        return await _db.Assets
            .CountAsync(a => a.Status == "Active" && a.CurrentValue > 0 && !processedIds.Contains(a.Id), ct);
    }

    public async Task<BulkDepreciationResult> BulkDepreciate(int periodYear, int periodMonth, CancellationToken ct)
    {
        var activeAssets = await _db.Assets
            .Where(a => a.Status == "Active")
            .ToListAsync(ct);

        var alreadyProcessed = await _db.AssetDepreciations
            .Where(d => d.PeriodYear == periodYear && d.PeriodMonth == periodMonth)
            .Select(d => d.AssetId)
            .ToListAsync(ct);

        var processed = 0;
        var skipped = 0;
        var totalAmount = 0m;

        foreach (var asset in activeAssets)
        {
            if (alreadyProcessed.Contains(asset.Id)) { skipped++; continue; }
            if (asset.CurrentValue <= 0) { skipped++; continue; }

            var amount = asset.DepreciationMethod == "StraightLine"
                ? Math.Round(asset.PurchaseCost / (asset.UsefulLifeYears * 12), 4)
                : Math.Round(asset.CurrentValue * (2m / asset.UsefulLifeYears) / 12, 4);

            if (amount <= 0) { skipped++; continue; }

            asset.ApplyDepreciation(amount);
            _db.AssetDepreciations.Add(AssetDepreciation.Create(
                asset.TenantId, asset.Id, periodYear, periodMonth, amount, asset.CurrentValue, "Bulk depreciation"));
            totalAmount += amount;
            processed++;
        }

        if (processed > 0) await _db.SaveChangesAsync(ct);
        return new BulkDepreciationResult(processed, skipped, totalAmount);
    }

    // Maintenance
    public async Task<IReadOnlyList<AssetMaintenanceDto>> GetMaintenanceLogs(Guid assetId, CancellationToken ct)
    {
        var rows = await _db.AssetMaintenances.AsNoTracking()
            .Where(m => m.AssetId == assetId)
            .OrderByDescending(m => m.MaintenanceDate)
            .ToListAsync(ct);
        return rows.Select(ToMaintenanceDto).ToList();
    }

    public async Task<Guid> CreateMaintenanceLog(Guid tenantId, Guid assetId, CreateMaintenanceRequest request, CancellationToken ct)
    {
        var log = AssetMaintenance.Create(tenantId, assetId, request.MaintenanceDate,
            request.Description, request.Vendor, request.Cost, request.Status, request.Notes);
        _db.AssetMaintenances.Add(log);
        await _db.SaveChangesAsync(ct);
        return log.Id;
    }

    public async Task UpdateMaintenanceLog(Guid id, UpdateMaintenanceRequest request, CancellationToken ct)
    {
        var log = await _db.AssetMaintenances.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Maintenance log not found.");
        log.Update(request.MaintenanceDate, request.Description, request.Vendor, request.Cost, request.Status, request.Notes);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteMaintenanceLog(Guid id, CancellationToken ct)
    {
        var log = await _db.AssetMaintenances.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Maintenance log not found.");
        _db.AssetMaintenances.Remove(log);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<(int Created, List<string> Errors)> ImportAssets(Guid tenantId, IReadOnlyList<ImportAssetRequest> rows, CancellationToken ct)
    {
        var created = 0;
        var errors = new List<string>();
        var count = await _db.Assets.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId, ct);

        foreach (var (row, i) in rows.Select((r, i) => (r, i)))
        {
            try
            {
                var assetCode = $"ASSET-{(count + created + 1):D4}";
                var asset = Asset.Create(
                    tenantId, assetCode, row.Name, row.Category,
                    row.PurchaseDate, row.PurchaseCost, row.UsefulLifeYears,
                    row.DepreciationMethod, row.Location, null, null);
                _db.Assets.Add(asset);
                created++;
            }
            catch (Exception ex)
            {
                errors.Add($"Row {i + 1} ({row.Name}): {ex.Message}");
            }
        }

        if (created > 0) await _db.SaveChangesAsync(ct);
        return (created, errors);
    }

    public async Task SyncAssignment(string assetCode, string? assignedTo, CancellationToken ct)
    {
        var asset = await _db.Assets.FirstOrDefaultAsync(a => a.AssetCode == assetCode, ct);
        if (asset is null) return;

        var previous = asset.AssignedTo;
        var next = assignedTo?.Trim();
        if (previous == next) return;

        asset.SyncAssignedTo(next);

        var current = await _db.AssetAssignmentHistories
            .Where(h => h.AssetId == asset.Id && h.ReturnedAt == null)
            .FirstOrDefaultAsync(ct);
        current?.Close(DateTime.UtcNow);

        if (!string.IsNullOrWhiteSpace(next))
            _db.AssetAssignmentHistories.Add(AssetAssignmentHistory.Create(asset.TenantId, asset.Id, next, DateTime.UtcNow));

        await _db.SaveChangesAsync(ct);
    }

    // Assignment history
    public async Task<IReadOnlyList<AssetAssignmentHistoryDto>> GetAssignmentHistory(Guid assetId, CancellationToken ct)
    {
        var rows = await _db.AssetAssignmentHistories.AsNoTracking()
            .Where(h => h.AssetId == assetId)
            .OrderByDescending(h => h.AssignedAt)
            .ToListAsync(ct);
        return rows.Select(h => new AssetAssignmentHistoryDto(h.Id, h.AssetId, h.AssignedTo, h.AssignedAt, h.ReturnedAt)).ToList();
    }

    // Categories
    public async Task<IReadOnlyList<AssetCategoryDto>> GetCategories(CancellationToken ct)
    {
        var rows = await _db.AssetCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        return rows.Select(c => new AssetCategoryDto(c.Id, c.Name, c.Description, c.CreatedAt)).ToList();
    }

    public async Task<Guid> CreateCategory(Guid tenantId, CreateAssetCategoryRequest request, CancellationToken ct)
    {
        var category = AssetCategory.Create(tenantId, request.Name, request.Description);
        _db.AssetCategories.Add(category);
        await _db.SaveChangesAsync(ct);
        return category.Id;
    }

    public async Task UpdateCategory(Guid id, UpdateAssetCategoryRequest request, CancellationToken ct)
    {
        var category = await _db.AssetCategories.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Category not found.");
        category.Update(request.Name, request.Description);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteCategory(Guid id, CancellationToken ct)
    {
        var category = await _db.AssetCategories.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Category not found.");
        _db.AssetCategories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }

    // Depreciation schedule preview
    public async Task<IReadOnlyList<DepreciationScheduleLineDto>> GetDepreciationSchedulePreview(Guid assetId, CancellationToken ct)
    {
        var asset = await _db.Assets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == assetId, ct);
        if (asset is null) return [];

        var lines = new List<DepreciationScheduleLineDto>();
        var value = asset.CurrentValue;
        if (value <= 0) return lines;

        var now = DateTime.UtcNow;
        int year = now.Year;
        int month = now.Month;

        // Project forward for remaining useful life (up to 240 months / 20 years)
        int maxMonths = asset.UsefulLifeYears * 12;
        for (int i = 0; i < maxMonths && value > 0; i++)
        {
            var opening = value;
            decimal amount = asset.DepreciationMethod == "StraightLine"
                ? Math.Round(asset.PurchaseCost / (asset.UsefulLifeYears * 12), 4)
                : Math.Round(value * (2m / asset.UsefulLifeYears) / 12, 4);

            amount = Math.Min(amount, value); // cap at current value
            value = Math.Max(0, value - amount);
            lines.Add(new(year, month, opening, amount, value));

            month++;
            if (month > 12) { month = 1; year++; }
        }
        return lines;
    }

    // Audits
    public async Task<IReadOnlyList<AssetAuditDto>> GetAudits(CancellationToken ct)
    {
        var audits = await _db.AssetAudits.AsNoTracking().OrderByDescending(a => a.AuditDate).ToListAsync(ct);
        var auditIds = audits.Select(a => a.Id).ToList();
        var items = await _db.AssetAuditItems.AsNoTracking()
            .Where(i => auditIds.Contains(i.AuditId))
            .ToListAsync(ct);
        return audits.Select(a => ToAuditDto(a, items.Where(i => i.AuditId == a.Id).ToList())).ToList();
    }

    public async Task<AssetAuditDto?> GetAudit(Guid id, CancellationToken ct)
    {
        var audit = await _db.AssetAudits.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, ct);
        if (audit is null) return null;
        var items = await _db.AssetAuditItems.AsNoTracking().Where(i => i.AuditId == id).ToListAsync(ct);
        return ToAuditDto(audit, items);
    }

    public async Task<IReadOnlyList<AssetAuditItemDto>> GetAuditItems(Guid auditId, CancellationToken ct)
    {
        var items = await _db.AssetAuditItems.AsNoTracking()
            .Where(i => i.AuditId == auditId)
            .OrderBy(i => i.AssetCode)
            .ToListAsync(ct);
        return items.Select(ToAuditItemDto).ToList();
    }

    public async Task<Guid> CreateAudit(Guid tenantId, CreateAuditRequest request, CancellationToken ct)
    {
        var audit = AssetAudit.Create(tenantId, request.Title, request.Description, request.AuditDate, request.InitiatedBy);
        _db.AssetAudits.Add(audit);

        // Add items for specified assets or all active assets
        List<Asset> assets;
        if (request.AssetIds?.Count > 0)
            assets = await _db.Assets.Where(a => request.AssetIds.Contains(a.Id)).ToListAsync(ct);
        else
            assets = await _db.Assets.Where(a => a.Status == "Active").ToListAsync(ct);

        foreach (var a in assets)
            _db.AssetAuditItems.Add(AssetAuditItem.Create(tenantId, audit.Id, a.Id, a.AssetCode, a.Name));

        await _db.SaveChangesAsync(ct);
        return audit.Id;
    }

    public async Task StartAudit(Guid id, CancellationToken ct)
    {
        var audit = await _db.AssetAudits.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Audit not found.");
        audit.Start();
        await _db.SaveChangesAsync(ct);
    }

    public async Task CompleteAudit(Guid id, CancellationToken ct)
    {
        var audit = await _db.AssetAudits.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Audit not found.");
        audit.Complete();
        await _db.SaveChangesAsync(ct);
    }

    public async Task VerifyAuditItem(Guid itemId, VerifyAuditItemRequest request, CancellationToken ct)
    {
        var item = await _db.AssetAuditItems.FindAsync([itemId], ct)
            ?? throw new InvalidOperationException("Audit item not found.");
        item.Verify(request.Status, request.VerifiedBy, request.Condition, request.Notes);
        await _db.SaveChangesAsync(ct);
    }

    // Transfer requests
    public async Task<IReadOnlyList<AssetTransferRequestDto>> GetTransferRequests(CancellationToken ct)
    {
        var rows = await _db.AssetTransferRequests.AsNoTracking()
            .OrderByDescending(t => t.RequestedAt).ToListAsync(ct);
        return rows.Select(ToTransferDto).ToList();
    }

    public async Task<AssetTransferRequestDto?> GetTransferRequest(Guid id, CancellationToken ct)
    {
        var t = await _db.AssetTransferRequests.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return t is null ? null : ToTransferDto(t);
    }

    public async Task<IReadOnlyList<AssetTransferRequestDto>> GetAssetTransferRequests(Guid assetId, CancellationToken ct)
    {
        var rows = await _db.AssetTransferRequests.AsNoTracking()
            .Where(t => t.AssetId == assetId)
            .OrderByDescending(t => t.RequestedAt).ToListAsync(ct);
        return rows.Select(ToTransferDto).ToList();
    }

    public async Task<Dictionary<string, string>> GetTransferStatuses(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var rows = await _db.AssetTransferRequests.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new { t.Id, t.Status })
            .ToListAsync(ct);
        return rows.ToDictionary(r => r.Id.ToString(), r => r.Status);
    }

    public async Task<Guid> CreateTransferRequest(Guid tenantId, CreateTransferRequestRequest request, CancellationToken ct)
    {
        var asset = await _db.Assets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == request.AssetId, ct)
            ?? throw new InvalidOperationException("Asset not found.");
        var tr = AssetTransferRequest.Create(tenantId, asset.Id, asset.AssetCode, asset.Name,
            request.RequestedBy, asset.Location, request.ToLocation, request.Reason);
        _db.AssetTransferRequests.Add(tr);
        await _db.SaveChangesAsync(ct);
        return tr.Id;
    }

    public async Task ApproveTransfer(Guid id, ApproveTransferRequest request, CancellationToken ct)
    {
        var tr = await _db.AssetTransferRequests.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Transfer request not found.");
        tr.Approve(request.ApprovedBy);
        await _db.SaveChangesAsync(ct);
    }

    public async Task RejectTransfer(Guid id, RejectTransferRequest request, CancellationToken ct)
    {
        var tr = await _db.AssetTransferRequests.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Transfer request not found.");
        tr.Reject(request.Reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task CompleteTransfer(Guid id, CancellationToken ct)
    {
        var tr = await _db.AssetTransferRequests.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Transfer request not found.");

        // Update the asset's location
        var asset = await _db.Assets.FindAsync([tr.AssetId], ct);
        if (asset is not null)
        {
            asset.Update(asset.Name, asset.Category, asset.PurchaseDate, asset.PurchaseCost,
                asset.UsefulLifeYears, asset.DepreciationMethod, tr.ToLocation,
                asset.AssignedTo, asset.Status, asset.Notes,
                asset.WarrantyExpiry, asset.InsurancePolicyNumber, asset.InsuranceExpiry, asset.HrAssetId);
        }
        tr.Complete();
        await _db.SaveChangesAsync(ct);
    }

    public async Task<TransferApprovalPolicyDto> GetTransferApprovalPolicy(CancellationToken ct)
    {
        var policy = await _db.AssetTransferApprovalPolicies
            .Include(p => p.Steps.OrderBy(s => s.Order))
            .FirstOrDefaultAsync(ct);
        if (policy is null)
            return new TransferApprovalPolicyDto(false, null, []);
        return new TransferApprovalPolicyDto(
            policy.IsEnabled,
            policy.RequireAboveValue,
            policy.Steps.OrderBy(s => s.Order)
                .Select(s => new TransferApprovalStepDto(s.Id, s.Order, s.ApproverName, s.ApproverEmail))
                .ToList());
    }

    public async Task SaveTransferApprovalPolicy(Guid tenantId, SaveTransferApprovalPolicyRequest request, CancellationToken ct)
    {
        var policy = await _db.AssetTransferApprovalPolicies
            .Include(p => p.Steps)
            .FirstOrDefaultAsync(ct);
        if (policy is null)
        {
            policy = AssetTransferApprovalPolicy.Create(tenantId, request.IsEnabled, request.RequireAboveValue);
            _db.AssetTransferApprovalPolicies.Add(policy);
        }
        else
        {
            policy.Update(request.IsEnabled, request.RequireAboveValue);
            _db.AssetTransferApprovalChainSteps.RemoveRange(policy.Steps);
            policy.Steps.Clear();
        }
        var steps = request.Steps
            .Select((s, i) => AssetTransferApprovalChainStep.Create(tenantId, policy.Id, i + 1, s.ApproverName, s.ApproverEmail))
            .ToList();
        policy.Steps.AddRange(steps);
        await _db.SaveChangesAsync(ct);
    }

    private static AssetDto ToDto(Asset a)
        => new(a.Id, a.AssetCode, a.Name, a.Category, a.PurchaseDate, a.PurchaseCost,
               a.UsefulLifeYears, a.DepreciationMethod, a.CurrentValue,
               a.Location, a.AssignedTo, a.Status, a.Notes,
               a.WarrantyExpiry, a.InsurancePolicyNumber, a.InsuranceExpiry, a.HrAssetId, a.CreatedAt,
               a.DisposalReason, a.DisposalProceeds, a.DisposedAt);

    private static AssetMaintenanceDto ToMaintenanceDto(AssetMaintenance m)
        => new(m.Id, m.AssetId, m.MaintenanceDate, m.Description, m.Vendor, m.Cost, m.Status, m.ResolvedDate, m.Notes, m.CreatedAt);

    private static AssetAuditDto ToAuditDto(AssetAudit a, IReadOnlyList<AssetAuditItem> items)
    {
        int verified = items.Count(i => i.Status != "Pending");
        return new(a.Id, a.Title, a.Description, a.AuditDate, a.Status, a.InitiatedBy, a.CompletedAt, a.CreatedAt, items.Count, verified);
    }

    private static AssetAuditItemDto ToAuditItemDto(AssetAuditItem i)
        => new(i.Id, i.AuditId, i.AssetId, i.AssetCode, i.AssetName, i.Status, i.VerifiedBy, i.VerifiedAt, i.Condition, i.Notes);

    private static AssetTransferRequestDto ToTransferDto(AssetTransferRequest t)
        => new(t.Id, t.AssetId, t.AssetCode, t.AssetName, t.RequestedBy, t.RequestedAt,
               t.FromLocation, t.ToLocation, t.Reason, t.Status,
               t.ApprovedBy, t.ApprovedAt, t.CompletedAt, t.RejectedReason);
}
