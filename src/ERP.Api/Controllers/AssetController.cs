using System.Text;
using ERP.Api.Documents;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Assets.Application;
using ERP.Modules.Finance.Application;
using ERP.Modules.HR.Application.Branches;
using ERP.Modules.HR.Application.Employees;
using ERP.Platform.Authorization;
using ERP.Platform.Email;
using ERP.Platform.Notifications;
using ERP.Platform.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
    private readonly ICurrentUserContext _currentUser;
    private readonly AssetRegisterPdfBuilder _pdfBuilder;
    private readonly DepreciationSchedulePdfBuilder _depSchedulePdf;
    private readonly IFinanceService _finance;
    private readonly INotificationService _notifications;
    private readonly IEmailSender _email;
    private readonly IEmailTemplateService _emailTemplates;
    private readonly PlatformDbContext _platformDb;
    private readonly IEmployeeReadService _employees;
    private readonly IBranchReadService _branches;

    public AssetController(IAssetService service, ITenantContext tenant, ICurrentUserContext currentUser, AssetRegisterPdfBuilder pdfBuilder, DepreciationSchedulePdfBuilder depSchedulePdf, IFinanceService finance, INotificationService notifications, IEmailSender email, IEmailTemplateService emailTemplates, PlatformDbContext platformDb, IEmployeeReadService employees, IBranchReadService branches)
    {
        _service = service;
        _tenant = tenant;
        _currentUser = currentUser;
        _pdfBuilder = pdfBuilder;
        _depSchedulePdf = depSchedulePdf;
        _finance = finance;
        _notifications = notifications;
        _email = email;
        _emailTemplates = emailTemplates;
        _platformDb = platformDb;
        _employees = employees;
        _branches = branches;
    }

    // Lookup endpoints — accessible with FixedAsset.View only (no HR permissions required)
    [HttpGet("lookup/employees")]
    public async Task<IActionResult> GetEmployeeLookup(CancellationToken ct)
    {
        var all = await _employees.GetAll(ct);
        return Ok(all.Where(e => e.Status == "Active")
            .Select(e => new { e.Id, e.EmployeeCode, e.FirstName, e.LastName, e.DesignationName }));
    }

    [HttpGet("lookup/branches")]
    public async Task<IActionResult> GetBranchLookup(CancellationToken ct)
    {
        var all = await _branches.GetAll(ct);
        return Ok(all.Select(b => new { b.Id, b.Name }));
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

    // Depreciation schedule preview
    [HttpGet("{id:guid}/depreciation-schedule/preview")]
    public async Task<IActionResult> GetDepreciationSchedulePreview(Guid id, CancellationToken ct)
    {
        var preview = await _service.GetDepreciationSchedulePreview(id, ct);
        return Ok(preview);
    }

    // Asset label SVG (barcode + details)
    [HttpGet("{id:guid}/label.svg")]
    public async Task<IActionResult> GetAssetLabel(Guid id, CancellationToken ct)
    {
        var asset = await _service.GetAsset(id, ct);
        if (asset is null) return NotFound();
        var svg = AssetLabelGenerator.Generate(asset);
        return Content(svg, "image/svg+xml");
    }

    // Audits
    [HttpGet("audits")]
    public async Task<IActionResult> GetAudits(CancellationToken ct) => Ok(await _service.GetAudits(ct));

    [HttpGet("audits/{id:guid}")]
    public async Task<IActionResult> GetAudit(Guid id, CancellationToken ct)
    {
        var audit = await _service.GetAudit(id, ct);
        return audit is null ? NotFound() : Ok(audit);
    }

    [HttpGet("audits/{id:guid}/items")]
    public async Task<IActionResult> GetAuditItems(Guid id, CancellationToken ct)
        => Ok(await _service.GetAuditItems(id, ct));

    [HttpPost("audits")]
    public async Task<IActionResult> CreateAudit([FromBody] CreateAuditRequest request, CancellationToken ct)
    {
        var id = await _service.CreateAudit(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPost("audits/{id:guid}/start")]
    public async Task<IActionResult> StartAudit(Guid id, CancellationToken ct)
    {
        await _service.StartAudit(id, ct);
        return NoContent();
    }

    [HttpPost("audits/{id:guid}/complete")]
    public async Task<IActionResult> CompleteAudit(Guid id, CancellationToken ct)
    {
        await _service.CompleteAudit(id, ct);
        return NoContent();
    }

    [HttpPost("audits/items/{itemId:guid}/verify")]
    public async Task<IActionResult> VerifyAuditItem(Guid itemId, [FromBody] VerifyAuditItemRequest request, CancellationToken ct)
    {
        await _service.VerifyAuditItem(itemId, request, ct);
        return NoContent();
    }

    // Transfer requests
    [HttpGet("transfers/statuses")]
    public async Task<IActionResult> GetTransferStatuses([FromQuery] string ids, CancellationToken ct)
    {
        var idList = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Guid.TryParse(s.Trim(), out var g) ? g : (Guid?)null)
            .Where(g => g.HasValue).Select(g => g!.Value).ToList();
        var statuses = await _service.GetTransferStatuses(idList, ct);
        return Ok(statuses);
    }

    [HttpGet("transfers")]
    public async Task<IActionResult> GetTransferRequests(CancellationToken ct) => Ok(await _service.GetTransferRequests(ct));

    [HttpGet("transfers/{id:guid}")]
    public async Task<IActionResult> GetTransferRequest(Guid id, CancellationToken ct)
    {
        var tr = await _service.GetTransferRequest(id, ct);
        return tr is null ? NotFound() : Ok(tr);
    }

    [HttpGet("{id:guid}/transfers")]
    public async Task<IActionResult> GetAssetTransferRequests(Guid id, CancellationToken ct)
        => Ok(await _service.GetAssetTransferRequests(id, ct));

    [HttpPost("transfers")]
    public async Task<IActionResult> CreateTransferRequest([FromBody] CreateTransferRequestRequest request, CancellationToken ct)
    {
        var transferId = await _service.CreateTransferRequest(_tenant.TenantId, request, ct);
        var transfer = await _service.GetTransferRequest(transferId, ct);

        // Notify approvers if the approval workflow is enabled and the policy applies
        var policy = await _service.GetTransferApprovalPolicy(ct);
        if (policy.IsEnabled && policy.Steps.Count > 0 && transfer is not null)
        {
            var asset = await _service.GetAsset(request.AssetId, ct);
            var assetValue = asset?.CurrentValue ?? 0m;
            var needsApproval = policy.RequireAboveValue is null || assetValue > policy.RequireAboveValue;

            if (needsApproval)
            {
                var approverEmails = policy.Steps.Select(s => s.ApproverEmail.Trim().ToLowerInvariant()).ToList();
                var approverUsers = await _platformDb.Users.AsNoTracking()
                    .Where(u => u.OrganisationId == _tenant.TenantId && approverEmails.Contains(u.Email))
                    .ToListAsync(ct);

                var actions = new NotificationAction[]
                {
                    new("Approve", "primary", PostUrl: $"/api/assets/transfers/{transferId}/approve"),
                    new("Reject",  "danger",  Link: $"/assets/transfers?action=reject&transfer={transferId}"),
                };

                foreach (var user in approverUsers)
                {
                    await _notifications.Create(
                        _tenant.TenantId, user.Id,
                        "Asset transfer awaiting your approval",
                        $"{request.RequestedBy} has requested to transfer {transfer.AssetCode} — {transfer.AssetName} to {transfer.ToLocation}.",
                        "/assets/transfers",
                        NotificationCategory.AssetTransferApprovalRequested, ct, actions);

                    var emailHtml = $"""
                        <p>Hello {user.FirstName},</p>
                        <p>An asset transfer request requires your approval:</p>
                        <ul>
                          <li><strong>Asset:</strong> {transfer.AssetCode} — {transfer.AssetName}</li>
                          <li><strong>Requested by:</strong> {request.RequestedBy}</li>
                          <li><strong>From:</strong> {transfer.FromLocation ?? "—"}</li>
                          <li><strong>To:</strong> {transfer.ToLocation}</li>
                          {(string.IsNullOrWhiteSpace(request.Reason) ? "" : $"<li><strong>Reason:</strong> {System.Security.SecurityElement.Escape(request.Reason)}</li>")}
                        </ul>
                        <p>Please log in to approve or reject this request.</p>
                        """;

                    _ = _email.SendAsync(user.Email,
                        $"Asset transfer approval required — {transfer.AssetCode}",
                        emailHtml, ct, context: "asset-transfer.approval-requested");
                }
            }
        }

        return Ok(new { id = transferId });
    }

    [HttpPost("transfers/{id:guid}/approve")]
    public async Task<IActionResult> ApproveTransfer(Guid id, CancellationToken ct)
    {
        var approvedBy = _currentUser.DisplayName;
        await _service.ApproveTransfer(id, new ApproveTransferRequest(approvedBy), ct);
        _ = _notifications.ClearActionsByUrlFragment($"transfer={id}", ct);
        return NoContent();
    }

    [HttpPost("transfers/{id:guid}/reject")]
    public async Task<IActionResult> RejectTransfer(Guid id, [FromBody] RejectTransferRequest request, CancellationToken ct)
    {
        await _service.RejectTransfer(id, request, ct);
        _ = _notifications.ClearActionsByUrlFragment($"transfer={id}", ct);
        return NoContent();
    }

    [HttpPost("transfers/{id:guid}/complete")]
    public async Task<IActionResult> CompleteTransfer(Guid id, CancellationToken ct)
    {
        await _service.CompleteTransfer(id, ct);
        return NoContent();
    }

    [HttpGet("transfers/approval-policy")]
    public async Task<IActionResult> GetTransferApprovalPolicy(CancellationToken ct)
        => Ok(await _service.GetTransferApprovalPolicy(ct));

    [HttpPut("transfers/approval-policy")]
    [RequirePermission("FixedAsset.ApproveTransfer")]
    public async Task<IActionResult> SaveTransferApprovalPolicy([FromBody] SaveTransferApprovalPolicyRequest request, CancellationToken ct)
    {
        await _service.SaveTransferApprovalPolicy(_tenant.TenantId, request, ct);
        return NoContent();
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

/// <summary>Generates Code 128 B SVG asset label.</summary>
internal static class AssetLabelGenerator
{
    // Code 128 B patterns (code values 0-102); each is 6 elements (bar widths alternating bar/space)
    private static readonly string[] Patterns =
    [
        "212222","222122","222221","121223","121322","131222","122213","122312","132212","221213",
        "221312","231212","112232","122132","122231","113222","123122","123221","223211","221132",
        "221231","213212","223112","312131","311222","321122","321221","312212","322112","322211",
        "212123","212321","232121","111323","131123","131321","112313","132113","132311","211313",
        "231113","231311","112133","112331","132131","113123","113321","133121","313121","211331",
        "231131","213113","213311","213131","311123","311321","331121","312113","312311","332111",
        "314111","221411","431111","111224","111422","121124","121421","141122","141221","112214",
        "112412","122114","122411","142112","142211","241211","221114","413111","241112","134111",
        "111242","121142","121241","114212","124112","124211","411212","421112","421211","212141",
        "214121","412121","111143","111341","131141","114113","114311","411113","411311","113141",
        "114131","311141","411131"
    ];
    private const string StartB = "211214"; // code 104
    private const string StopCode = "2331112"; // code 106 (13 modules)

    private static (string Svg, int Width) EncodeBarcode(string text, int x, int y, int height)
    {
        var allPatterns = new List<string> { StartB };
        int checksum = 104;
        for (int i = 0; i < text.Length; i++)
        {
            int v = Math.Clamp(text[i] - 32, 0, 94);
            checksum += (i + 1) * v;
            allPatterns.Add(Patterns[v]);
        }
        allPatterns.Add(Patterns[checksum % 103]);
        allPatterns.Add(StopCode);

        var sb = new StringBuilder();
        int xPos = x;
        bool isBar = true;
        foreach (var pat in allPatterns)
        {
            foreach (char c in pat)
            {
                int w = (c - '0') * 2;
                if (isBar)
                    sb.Append($"<rect x=\"{xPos}\" y=\"{y}\" width=\"{w}\" height=\"{height}\" fill=\"#111\"/>");
                xPos += w;
                isBar = !isBar;
            }
        }
        return (sb.ToString(), xPos - x);
    }

    private static string Esc(string? s) => System.Security.SecurityElement.Escape(s ?? "") ?? "";

    public static string Generate(AssetDto asset)
    {
        const int padding = 16;
        const int barcodeY = 56;
        const int barcodeH = 54;
        int barcodeX = padding;
        var (barsSvg, barcodeW) = EncodeBarcode(asset.AssetCode, barcodeX, barcodeY, barcodeH);
        int width = Math.Max(260, barcodeW + padding * 2);

        return $"""
<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="192" viewBox="0 0 {width} 192">
  <rect width="{width}" height="192" rx="4" fill="white" stroke="#d1d5db" stroke-width="1"/>
  <text x="{width / 2}" y="22" text-anchor="middle" font-family="Arial,sans-serif" font-size="13" font-weight="bold" fill="#111">{Esc(asset.Name)}</text>
  <text x="{width / 2}" y="40" text-anchor="middle" font-family="Arial,sans-serif" font-size="10" fill="#6b7280">{Esc(asset.Location ?? "No location")}</text>
  {barsSvg}
  <text x="{width / 2}" y="128" text-anchor="middle" font-family="Courier New,monospace" font-size="11" fill="#374151">{Esc(asset.AssetCode)}</text>
  <line x1="{padding}" y1="140" x2="{width - padding}" y2="140" stroke="#e5e7eb" stroke-width="1"/>
  <text x="{padding}" y="155" font-family="Arial,sans-serif" font-size="9" fill="#6b7280">Category</text>
  <text x="{padding}" y="168" font-family="Arial,sans-serif" font-size="10" fill="#374151">{Esc(asset.Category ?? "—")}</text>
  <text x="{width / 2 + 4}" y="155" font-family="Arial,sans-serif" font-size="9" fill="#6b7280">Current Value</text>
  <text x="{width / 2 + 4}" y="168" font-family="Arial,sans-serif" font-size="10" fill="#374151">{asset.CurrentValue:N2}</text>
  <text x="{width / 2}" y="184" text-anchor="middle" font-family="Arial,sans-serif" font-size="8" fill="#9ca3af">{Esc(asset.Status)} · {asset.PurchaseDate:yyyy-MM-dd}</text>
</svg>
""";
    }
}
