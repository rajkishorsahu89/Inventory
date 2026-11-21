using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using ERP.Platform.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/finance")]
[Authorize]
[RequireModule("FINANCE")]
[RequirePermission("Finance.View")]
public class FinanceController : ControllerBase
{
    private readonly IFinanceService _finance;
    private readonly ITenantContext _tenant;

    public FinanceController(IFinanceService finance, ITenantContext tenant)
    {
        _finance = finance;
        _tenant = tenant;
    }

    // ── Chart of Accounts ─────────────────────────────────────────────────────

    [HttpGet("accounts")]
    public async Task<IActionResult> GetAccounts(CancellationToken ct)
        => Ok(await _finance.GetAccounts(ct));

    [HttpPost("accounts")]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.CreateAccount(_tenant.TenantId, request, ct) });

    [HttpPut("accounts/{id:guid}")]
    public async Task<IActionResult> UpdateAccount(Guid id, [FromBody] UpdateAccountRequest request, CancellationToken ct)
    {
        await _finance.UpdateAccount(id, request, ct);
        return NoContent();
    }

    [HttpPost("accounts/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleAccount(Guid id, CancellationToken ct)
    {
        await _finance.ToggleAccount(id, ct);
        return NoContent();
    }

    // ── Journal Entries ───────────────────────────────────────────────────────

    [HttpGet("journal-entries")]
    public async Task<IActionResult> GetJournalEntries(CancellationToken ct)
        => Ok(await _finance.GetJournalEntries(ct));

    [HttpGet("journal-entries/{id:guid}")]
    public async Task<IActionResult> GetJournalEntry(Guid id, CancellationToken ct)
    {
        var entry = await _finance.GetJournalEntry(id, ct);
        return entry is null ? NotFound() : Ok(entry);
    }

    [HttpPost("journal-entries")]
    public async Task<IActionResult> CreateJournalEntry([FromBody] CreateJournalEntryRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.CreateJournalEntry(_tenant.TenantId, request, ct) });

    [HttpPost("journal-entries/{id:guid}/post")]
    public async Task<IActionResult> PostJournalEntry(Guid id, CancellationToken ct)
    {
        await _finance.PostJournalEntry(id, ct);
        return NoContent();
    }

    // ── Budgets ───────────────────────────────────────────────────────────────

    [HttpGet("budgets")]
    public async Task<IActionResult> GetBudgets(CancellationToken ct)
        => Ok(await _finance.GetBudgets(ct));

    [HttpPost("budgets")]
    public async Task<IActionResult> CreateBudget([FromBody] CreateBudgetRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.CreateBudget(_tenant.TenantId, request, ct) });

    [HttpGet("budgets/{id:guid}")]
    public async Task<IActionResult> GetBudget(Guid id, CancellationToken ct)
    {
        var budget = await _finance.GetBudget(id, ct);
        return budget is null ? NotFound() : Ok(budget);
    }

    [HttpPut("budgets/{id:guid}/lines")]
    public async Task<IActionResult> UpsertBudgetLines(Guid id, [FromBody] List<UpsertBudgetLineRequest> lines, CancellationToken ct)
    {
        await _finance.UpsertBudgetLines(id, _tenant.TenantId, lines, ct);
        return NoContent();
    }

    [HttpGet("budgets/{id:guid}/variance")]
    public async Task<IActionResult> GetBudgetVariance(Guid id, CancellationToken ct)
    {
        var variance = await _finance.GetBudgetVariance(id, ct);
        return variance is null ? NotFound() : Ok(variance);
    }

    // ── Bank Reconciliation ───────────────────────────────────────────────────

    [HttpGet("bank-accounts")]
    public async Task<IActionResult> GetBankAccounts(CancellationToken ct) => Ok(await _finance.GetBankAccounts(ct));

    [HttpPost("bank-accounts")]
    public async Task<IActionResult> CreateBankAccount([FromBody] CreateBankAccountRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.CreateBankAccount(_tenant.TenantId, request, ct) });

    [HttpGet("bank-accounts/{id:guid}/lines")]
    public async Task<IActionResult> GetStatementLines(Guid id, CancellationToken ct)
        => Ok(await _finance.GetStatementLines(id, ct));

    [HttpPost("bank-accounts/{id:guid}/lines")]
    public async Task<IActionResult> AddStatementLine(Guid id, [FromBody] AddStatementLineRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.AddStatementLine(_tenant.TenantId, id, request, ct) });

    [HttpPost("bank-lines/{id:guid}/reconcile")]
    public async Task<IActionResult> ReconcileLine(Guid id, CancellationToken ct)
    {
        await _finance.ReconcileLine(id, ct);
        return NoContent();
    }

    [HttpPost("bank-lines/{id:guid}/unreconcile")]
    public async Task<IActionResult> UnreconcileLine(Guid id, CancellationToken ct)
    {
        await _finance.UnreconcileLine(id, ct);
        return NoContent();
    }

    // ── GST Returns ───────────────────────────────────────────────────────────

    [HttpGet("gst-returns")]
    public async Task<IActionResult> GetGstReturns(CancellationToken ct) => Ok(await _finance.GetGstReturns(ct));

    [HttpPost("gst-returns")]
    public async Task<IActionResult> DraftGstReturn([FromBody] DraftGstReturnRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.DraftGstReturn(_tenant.TenantId, request, ct) });

    [HttpPost("gst-returns/{id:guid}/file")]
    public async Task<IActionResult> FileGstReturn(Guid id, CancellationToken ct)
    {
        await _finance.FileGstReturn(id, ct);
        return NoContent();
    }

    // ── Expense Claims ────────────────────────────────────────────────────────

    [HttpGet("expense-claims")]
    public async Task<IActionResult> GetExpenseClaims(CancellationToken ct) => Ok(await _finance.GetExpenseClaims(ct));

    [HttpPost("expense-claims")]
    public async Task<IActionResult> CreateExpenseClaim([FromBody] CreateExpenseClaimRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.CreateExpenseClaim(_tenant.TenantId, request, ct) });

    [HttpPost("expense-claims/{id:guid}/submit")]
    public async Task<IActionResult> SubmitExpenseClaim(Guid id, CancellationToken ct) { await _finance.SubmitExpenseClaim(id, ct); return NoContent(); }

    [HttpPost("expense-claims/{id:guid}/approve")]
    public async Task<IActionResult> ApproveExpenseClaim(Guid id, CancellationToken ct) { await _finance.ApproveExpenseClaim(id, ct); return NoContent(); }

    [HttpPost("expense-claims/{id:guid}/reject")]
    public async Task<IActionResult> RejectExpenseClaim(Guid id, [FromBody] RejectExpenseRequest request, CancellationToken ct) { await _finance.RejectExpenseClaim(id, request.Reason, ct); return NoContent(); }

    [HttpPost("expense-claims/{id:guid}/reimburse")]
    public async Task<IActionResult> ReimburseExpenseClaim(Guid id, CancellationToken ct) { await _finance.ReimburseExpenseClaim(id, ct); return NoContent(); }

    // ── Recurring Journal Templates ───────────────────────────────────────────

    [HttpGet("recurring-templates")]
    public async Task<IActionResult> GetRecurringTemplates(CancellationToken ct) => Ok(await _finance.GetRecurringTemplates(ct));

    [HttpGet("recurring-templates/{id:guid}")]
    public async Task<IActionResult> GetRecurringTemplate(Guid id, CancellationToken ct)
    {
        var t = await _finance.GetRecurringTemplate(id, ct);
        return t is null ? NotFound() : Ok(t);
    }

    [HttpPost("recurring-templates")]
    public async Task<IActionResult> CreateRecurringTemplate([FromBody] CreateRecurringTemplateRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.CreateRecurringTemplate(_tenant.TenantId, request, ct) });

    [HttpPut("recurring-templates/{id:guid}")]
    public async Task<IActionResult> UpdateRecurringTemplate(Guid id, [FromBody] UpdateRecurringTemplateRequest request, CancellationToken ct)
    {
        await _finance.UpdateRecurringTemplate(id, request, ct);
        return NoContent();
    }

    [HttpDelete("recurring-templates/{id:guid}")]
    public async Task<IActionResult> DeleteRecurringTemplate(Guid id, CancellationToken ct)
    {
        await _finance.DeleteRecurringTemplate(id, ct);
        return NoContent();
    }

    [HttpPost("recurring-templates/{id:guid}/toggle")]
    public async Task<IActionResult> ToggleRecurringTemplate(Guid id, CancellationToken ct)
    {
        await _finance.ToggleRecurringTemplate(id, ct);
        return NoContent();
    }

    // ── Expense Claim Attachments ─────────────────────────────────────────────

    [HttpPost("expense-claims/{id:guid}/attachment")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadExpenseAttachment(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest("No file provided.");
        await using var stream = file.OpenReadStream();
        await _finance.AttachExpenseReceipt(id, stream, file.FileName, file.ContentType, ct);
        return NoContent();
    }

    [HttpGet("expense-claims/{id:guid}/attachment")]
    public async Task<IActionResult> DownloadExpenseAttachment(Guid id, CancellationToken ct)
    {
        var (stream, fileName, contentType) = await _finance.GetExpenseAttachment(id, ct);
        return File(stream, contentType, fileName);
    }

    // ── Financial Periods ─────────────────────────────────────────────────────

    [HttpGet("periods")]
    public async Task<IActionResult> GetFinancialPeriods(CancellationToken ct) => Ok(await _finance.GetFinancialPeriods(ct));

    [HttpPost("periods/generate")]
    public async Task<IActionResult> GeneratePeriods([FromBody] GeneratePeriodsRequest request, CancellationToken ct)
    {
        await _finance.GeneratePeriods(_tenant.TenantId, request.Year, ct);
        return NoContent();
    }

    [HttpPost("periods/close")]
    public async Task<IActionResult> CloseFinancialPeriod([FromBody] ClosePeriodRequest request, CancellationToken ct)
    {
        var user = User.Identity?.Name ?? "System";
        await _finance.CloseFinancialPeriod(_tenant.TenantId, request.Year, request.Month, user, ct);
        return NoContent();
    }

    [HttpPost("periods/reopen")]
    public async Task<IActionResult> ReopenFinancialPeriod([FromBody] ClosePeriodRequest request, CancellationToken ct)
    {
        await _finance.ReopenFinancialPeriod(_tenant.TenantId, request.Year, request.Month, ct);
        return NoContent();
    }

    // ── Journal Approval ──────────────────────────────────────────────────────

    [HttpPost("journal-entries/{id:guid}/approve")]
    public async Task<IActionResult> ApproveJournalEntry(Guid id, CancellationToken ct)
    {
        await _finance.ApproveJournalEntry(id, ct);
        return NoContent();
    }

    [HttpPost("journal-entries/{id:guid}/reject")]
    public async Task<IActionResult> RejectJournalEntry(Guid id, [FromBody] RejectJournalRequest request, CancellationToken ct)
    {
        await _finance.RejectJournalEntry(id, request.Reason, ct);
        return NoContent();
    }

    // ── Bank Auto-Matching ────────────────────────────────────────────────────

    [HttpPost("bank-accounts/{id:guid}/auto-match")]
    public async Task<IActionResult> AutoMatchStatementLines(Guid id, CancellationToken ct)
    {
        var count = await _finance.AutoMatchStatementLines(id, ct);
        return Ok(new { matched = count });
    }

    // ── FX Revaluation ────────────────────────────────────────────────────────

    [HttpPost("journal-entries/revalue")]
    public async Task<IActionResult> CreateRevaluationJournal([FromBody] RevaluationRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.CreateRevaluationJournal(_tenant.TenantId, request.FromCurrency, request.NewRate, request.Description ?? "", ct) });

    // ── Asset Depreciation ────────────────────────────────────────────────────

    [HttpPost("depreciation-journal")]
    public async Task<IActionResult> PostAssetDepreciationJournal([FromBody] AssetDepreciationRequest request, CancellationToken ct)
        => Ok(new { id = await _finance.PostAssetDepreciationJournal(_tenant.TenantId, request.AssetId, request.AssetName, request.Amount, request.PeriodDate, ct) });
}

public record RejectExpenseRequest(string Reason);
public record GeneratePeriodsRequest(int Year);
public record ClosePeriodRequest(int Year, int Month);
public record RejectJournalRequest(string Reason);
public record RevaluationRequest(string FromCurrency, decimal NewRate, string? Description);
public record AssetDepreciationRequest(Guid AssetId, string AssetName, decimal Amount, DateTime PeriodDate);
