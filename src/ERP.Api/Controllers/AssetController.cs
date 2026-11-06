using ERP.Api.Documents;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using ERP.Modules.Finance.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/assets")]
[Authorize]
[RequireModule("ASSETS")]
[RequirePermission("FixedAsset.View")]
public class AssetController : ControllerBase
{
    private readonly IAssetService _service;
    private readonly ITenantContext _tenant;
    private readonly AssetRegisterPdfBuilder _pdfBuilder;
    private readonly DepreciationSchedulePdfBuilder _depSchedulePdf;
    private readonly IFinanceService _finance;

    public AssetController(IAssetService service, ITenantContext tenant, AssetRegisterPdfBuilder pdfBuilder, DepreciationSchedulePdfBuilder depSchedulePdf, IFinanceService finance)
    {
        _service = service;
        _tenant = tenant;
        _pdfBuilder = pdfBuilder;
        _depSchedulePdf = depSchedulePdf;
        _finance = finance;
    }

    [HttpGet]
    public async Task<IActionResult> GetAssets(CancellationToken ct) => Ok(await _service.GetAssets(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetAsset(Guid id, CancellationToken ct)
    {
        var asset = await _service.GetAsset(id, ct);
        return asset is null ? NotFound() : Ok(asset);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsset([FromBody] CreateAssetRequest request, CancellationToken ct)
    {
        var id = await _service.CreateAsset(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsset(Guid id, [FromBody] UpdateAssetRequest request, CancellationToken ct)
    {
        await _service.UpdateAsset(id, request, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/dispose")]
    public async Task<IActionResult> DisposeAsset(Guid id, [FromBody] DisposeAssetRequest request, CancellationToken ct)
    {
        var asset = await _service.GetAsset(id, ct);
        await _service.DisposeAsset(id, request, ct);

        // GL: Dr Expense (net book value loss) / Cr Asset — best-effort
        if (asset is not null && asset.CurrentValue > 0)
        {
            var nbv = asset.CurrentValue;
            var proceeds = request.Proceeds ?? 0m;
            var loss = Math.Max(0m, nbv - proceeds);
            var gain = Math.Max(0m, proceeds - nbv);
            var lines = new List<AutoJournalLine>();
            if (loss > 0) lines.Add(new("Expense", loss, 0));
            if (gain > 0) lines.Add(new("Revenue", 0, gain));
            if (lines.Count > 0 || proceeds > 0)
            {
                if (proceeds > 0) lines.Insert(0, new("Asset", proceeds, 0));
                if (lines.Count >= 2)
                    _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                        $"Asset disposed — {asset.AssetCode} {asset.Name}", asset.AssetCode, lines, ct);
            }
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/revalue")]
    public async Task<IActionResult> RevalueAsset(Guid id, [FromBody] RevalueAssetRequest request, CancellationToken ct)
    {
        var asset = await _service.GetAsset(id, ct);
        await _service.RevalueAsset(id, request, ct);

        // GL: upward revaluation → Dr Asset, Cr Revenue (surplus); downward → Dr Expense, Cr Asset
        if (asset is not null)
        {
            var diff = request.NewValue - asset.CurrentValue;
            if (Math.Abs(diff) > 0.01m)
            {
                var lines = diff > 0
                    ? new List<AutoJournalLine> { new("Asset", diff, 0), new("Revenue", 0, diff) }
                    : new List<AutoJournalLine> { new("Expense", -diff, 0), new("Asset", 0, -diff) };
                _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                    $"Asset revalued — {asset.AssetCode} {asset.Name} ({(diff > 0 ? "+" : "")}{diff:N2})",
                    asset.AssetCode, lines, ct);
            }
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/depreciate")]
    public async Task<IActionResult> RecordDepreciation(Guid id, [FromBody] RecordDepreciationRequest request, CancellationToken ct)
    {
        var asset = await _service.GetAsset(id, ct);
        await _service.RecordDepreciation(id, request, ct);

        // GL: Dr Depreciation Expense, Cr Asset — best-effort
        if (request.Amount > 0)
            _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                $"Depreciation — {asset?.AssetCode} {asset?.Name} {request.PeriodYear}/{request.PeriodMonth:D2}",
                asset?.AssetCode ?? id.ToString(),
                [new("Expense", request.Amount, 0), new("Asset", 0, request.Amount)],
                ct);

        return NoContent();
    }

    [HttpGet("{id:guid}/depreciations")]
    public async Task<IActionResult> GetDepreciations(Guid id, CancellationToken ct)
        => Ok(await _service.GetDepreciations(id, ct));

    [HttpGet("bulk-depreciate/pending-count")]
    public async Task<IActionResult> GetDepreciationPendingCount([FromQuery] int year, [FromQuery] int month, CancellationToken ct)
        => Ok(new { pendingCount = await _service.GetDepreciationPendingCount(year, month, ct) });

    [HttpPost("bulk-depreciate")]
    public async Task<IActionResult> BulkDepreciate([FromBody] BulkDepreciateRequest request, CancellationToken ct)
    {
        var result = await _service.BulkDepreciate(request.PeriodYear, request.PeriodMonth, ct);

        // GL: Dr Depreciation Expense, Cr Asset (total for the period) — best-effort
        if (result.TotalAmount > 0)
            _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                $"Bulk depreciation — {request.PeriodYear}/{request.PeriodMonth:D2} ({result.Processed} assets)",
                $"DEP-{request.PeriodYear}-{request.PeriodMonth:D2}",
                [new("Expense", result.TotalAmount, 0), new("Asset", 0, result.TotalAmount)],
                ct);

        return Ok(result);
    }

    // Maintenance
    [HttpGet("{id:guid}/maintenance")]
    public async Task<IActionResult> GetMaintenanceLogs(Guid id, CancellationToken ct)
        => Ok(await _service.GetMaintenanceLogs(id, ct));

    [HttpPost("{id:guid}/maintenance")]
    public async Task<IActionResult> CreateMaintenanceLog(Guid id, [FromBody] CreateMaintenanceRequest request, CancellationToken ct)
    {
        var logId = await _service.CreateMaintenanceLog(_tenant.TenantId, id, request, ct);
        return Ok(new { id = logId });
    }

    [HttpPut("maintenance/{logId:guid}")]
    public async Task<IActionResult> UpdateMaintenanceLog(Guid logId, [FromBody] UpdateMaintenanceRequest request, CancellationToken ct)
    {
        await _service.UpdateMaintenanceLog(logId, request, ct);
        return NoContent();
    }

    [HttpDelete("maintenance/{logId:guid}")]
    public async Task<IActionResult> DeleteMaintenanceLog(Guid logId, CancellationToken ct)
    {
        await _service.DeleteMaintenanceLog(logId, ct);
        return NoContent();
    }

    // Assignment history
    [HttpGet("{id:guid}/assignment-history")]
    public async Task<IActionResult> GetAssignmentHistory(Guid id, CancellationToken ct)
        => Ok(await _service.GetAssignmentHistory(id, ct));

    [HttpPost("import")]
    public async Task<IActionResult> ImportAssets([FromBody] IReadOnlyList<ERP.Modules.Assets.Application.ImportAssetRequest> rows, CancellationToken ct)
    {
        var (created, errors) = await _service.ImportAssets(_tenant.TenantId, rows, ct);
        return Ok(new { created, errors });
    }

    [HttpGet("export/pdf")]
    public async Task<IActionResult> ExportPdf(CancellationToken ct)
    {
        var pdf = await _pdfBuilder.Build(ct);
        return File(pdf, "application/pdf", "Asset-Register.pdf");
    }

    [HttpGet("{id:guid}/depreciation-schedule/pdf")]
    public async Task<IActionResult> GetDepreciationSchedulePdf(Guid id, CancellationToken ct)
    {
        var result = await _depSchedulePdf.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, assetCode) = result.Value;
        return File(pdf, "application/pdf", $"Depreciation-{assetCode}.pdf");
    }

    // Categories
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken ct) => Ok(await _service.GetCategories(ct));

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateAssetCategoryRequest request, CancellationToken ct)
    {
        var id = await _service.CreateCategory(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("categories/{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateAssetCategoryRequest request, CancellationToken ct)
    {
        await _service.UpdateCategory(id, request, ct);
        return NoContent();
    }

    [HttpDelete("categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        await _service.DeleteCategory(id, ct);
        return NoContent();
    }
}

public record BulkDepreciateRequest(int PeriodYear, int PeriodMonth);
