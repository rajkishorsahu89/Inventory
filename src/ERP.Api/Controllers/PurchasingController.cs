using ERP.Api.Documents;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using ERP.Modules.Inventory.Application;
using ERP.Modules.Purchasing.Application;
using ERP.Modules.Workflows.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/purchasing")]
[Authorize]
[RequireModule("PURCHASING")]
[RequirePermission("Purchasing.View")]
public class PurchasingController : ControllerBase
{
    private readonly IPurchasingService _purchasing;
    private readonly IInventoryService _inventory;
    private readonly IFinanceService _finance;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserContext _currentUser;
    private readonly INotificationService _notifications;
    private readonly IWorkflowsService _workflows;
    private readonly PurchaseOrderPdfBuilder _purchaseOrderPdf;
    private readonly PurchaseOrderEmailSender _purchaseOrderEmail;

    public PurchasingController(IPurchasingService purchasing, IInventoryService inventory, IFinanceService finance,
        ITenantContext tenant, ICurrentUserContext currentUser, INotificationService notifications,
        IWorkflowsService workflows, PurchaseOrderPdfBuilder purchaseOrderPdf,
        PurchaseOrderEmailSender purchaseOrderEmail)
    {
        _purchasing = purchasing; _inventory = inventory; _finance = finance; _tenant = tenant;
        _currentUser = currentUser; _notifications = notifications;
        _workflows = workflows;
        _purchaseOrderPdf = purchaseOrderPdf; _purchaseOrderEmail = purchaseOrderEmail;
    }

    [HttpGet("suppliers")]
    public async Task<IActionResult> GetSuppliers(CancellationToken ct) => Ok(await _purchasing.GetSuppliers(ct));

    [HttpPost("suppliers")]
    public async Task<IActionResult> CreateSupplier([FromBody] CreateSupplierRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateSupplier(_tenant.TenantId, request, ct) });

    [HttpPut("suppliers/{id:guid}")]
    public async Task<IActionResult> UpdateSupplier(Guid id, [FromBody] UpdateSupplierRequest request, CancellationToken ct)
    {
        await _purchasing.UpdateSupplier(id, request, ct);
        return NoContent();
    }

    [HttpDelete("suppliers/{id:guid}")]
    public async Task<IActionResult> DeleteSupplier(Guid id, CancellationToken ct)
    {
        await _purchasing.DeleteSupplier(id, ct);
        return NoContent();
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken ct) => Ok(await _purchasing.GetOrders(ct));

    [HttpGet("orders/{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await _purchasing.GetOrder(id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder([FromBody] CreatePurchaseOrderRequest request, CancellationToken ct)
    {
        var id = await _purchasing.CreateOrder(_tenant.TenantId, request, ct);
        _ = Task.Run(async () => {
            try {
                var po = await _purchasing.GetOrder(id, CancellationToken.None);
                var total = po?.Lines.Sum(l => l.OrderedQty * l.UnitPrice);
                await _workflows.StartWorkflow(_tenant.TenantId, "PurchaseOrder", id, total, _currentUser.UserId, po?.PoNumber, CancellationToken.None);
            } catch { }
        });
        return Ok(new { id });
    }

    [HttpPost("orders/{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct)
    {
        await _purchasing.SubmitOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var order = await _purchasing.GetOrder(id, ct);
        await _purchasing.ApproveOrder(id, ct);
        if (order is not null)
            _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                $"PO approved: {order.PoNumber}",
                $"Purchase order {order.PoNumber} from {order.SupplierName} has been approved.",
                "/purchasing/orders", NotificationCategory.PurchaseOrderApproved, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/receive")]
    public async Task<IActionResult> Receive(Guid id, CancellationToken ct)
    {
        var order = await _purchasing.GetOrder(id, ct);
        if (order is null) return NotFound();

        // Create stock-in movement for each line
        foreach (var line in order.Lines)
        {
            try
            {
                await _inventory.AdjustStock(line.ProductId, new AdjustStockRequest("In", line.OrderedQty, $"Received via {order.PoNumber}"), ct);
            }
            catch { /* product may not exist in inventory — skip */ }
        }

        await _purchasing.ReceiveOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _purchasing.CancelOrder(id, ct);
        return NoContent();
    }

    [HttpGet("orders/{id:guid}/pdf")]
    public async Task<IActionResult> GetPurchaseOrderPdf(Guid id, CancellationToken ct)
    {
        var result = await _purchaseOrderPdf.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, poNumber) = result.Value;
        return File(pdf, "application/pdf", $"{poNumber}.pdf");
    }

    [HttpPost("orders/{id:guid}/email")]
    public async Task<IActionResult> EmailPurchaseOrder(Guid id, CancellationToken ct)
    {
        try
        {
            await _purchaseOrderEmail.Send(id, _tenant.TenantId, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // RFQs
    [HttpGet("rfqs")]
    public async Task<IActionResult> GetRfqs(CancellationToken ct) => Ok(await _purchasing.GetRfqs(ct));

    [HttpGet("rfqs/{id:guid}")]
    public async Task<IActionResult> GetRfq(Guid id, CancellationToken ct)
    {
        var r = await _purchasing.GetRfq(id, ct);
        return r is null ? NotFound() : Ok(r);
    }

    [HttpPost("rfqs")]
    public async Task<IActionResult> CreateRfq([FromBody] CreateRfqRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateRfq(_tenant.TenantId, request, ct) });

    [HttpPost("rfqs/{id:guid}/send")]
    public async Task<IActionResult> SendRfq(Guid id, CancellationToken ct)
    { await _purchasing.SendRfq(id, ct); return NoContent(); }

    [HttpPost("rfqs/{id:guid}/receive")]
    public async Task<IActionResult> MarkRfqReceived(Guid id, CancellationToken ct)
    {
        var rfq = await _purchasing.GetRfq(id, ct);
        await _purchasing.MarkRfqReceived(id, ct);
        if (rfq is not null)
            _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                $"RFQ response received: {rfq.RfqNumber}",
                $"Supplier {rfq.SupplierName} responded to {rfq.RfqNumber}.",
                "/purchasing/rfqs", NotificationCategory.RfqReceived, ct);
        return NoContent();
    }

    [HttpPost("rfqs/{id:guid}/convert")]
    public async Task<IActionResult> ConvertRfqToOrder(Guid id, CancellationToken ct)
        => Ok(new { id = await _purchasing.ConvertRfqToOrder(id, ct) });

    [HttpPost("rfqs/{id:guid}/cancel")]
    public async Task<IActionResult> CancelRfq(Guid id, CancellationToken ct)
    { await _purchasing.CancelRfq(id, ct); return NoContent(); }

    // Supplier invoices (AP)
    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(CancellationToken ct) => Ok(await _purchasing.GetInvoices(ct));

    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> GetInvoice(Guid id, CancellationToken ct)
    {
        var inv = await _purchasing.GetInvoice(id, ct);
        return inv is null ? NotFound() : Ok(inv);
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateSupplierInvoiceRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateInvoice(_tenant.TenantId, request, ct) });

    [HttpPost("invoices/{id:guid}/pay")]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordPaymentRequest request, CancellationToken ct)
    {
        await _purchasing.RecordInvoicePayment(id, request, ct);
        return NoContent();
    }

    [HttpPost("invoices/{id:guid}/attachment")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10 MB
    public async Task<IActionResult> UploadInvoiceAttachment(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");
        await using var stream = file.OpenReadStream();
        await _purchasing.AttachInvoiceFile(id, stream, file.FileName, file.ContentType, ct);
        return NoContent();
    }

    [HttpGet("invoices/{id:guid}/attachment")]
    public async Task<IActionResult> DownloadInvoiceAttachment(Guid id, CancellationToken ct)
    {
        var (stream, fileName, contentType) = await _purchasing.GetInvoiceAttachment(id, ct);
        return File(stream, contentType, fileName);
    }

    // GRN
    [HttpGet("grns")]
    public async Task<IActionResult> GetGrns(CancellationToken ct) => Ok(await _purchasing.GetGrns(ct));

    [HttpGet("grns/{id:guid}")]
    public async Task<IActionResult> GetGrn(Guid id, CancellationToken ct)
    {
        var grn = await _purchasing.GetGrn(id, ct);
        return grn is null ? NotFound() : Ok(grn);
    }

    [HttpPost("grns")]
    public async Task<IActionResult> CreateGrn([FromBody] CreateGrnRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateGrn(_tenant.TenantId, request, ct) });

    [HttpPost("grns/{id:guid}/confirm")]
    public async Task<IActionResult> ConfirmGrn(Guid id, CancellationToken ct)
    {
        var grn = await _purchasing.GetGrn(id, ct);
        if (grn is null) return NotFound();

        // Adjust inventory stock for each line
        foreach (var line in grn.Lines)
        {
            try
            {
                await _inventory.AdjustStock(line.ProductId, new AdjustStockRequest("In", line.ReceivedQty, $"GRN {grn.GrnNumber}"), ct);
            }
            catch { /* product may not exist in inventory — skip */ }
        }

        await _purchasing.ConfirmGrn(id, ct);

        // Auto-post: DR Inventory (Asset), CR Accounts Payable (Liability)
        // Convert to base currency using the PO's exchange rate.
        if (grn.TotalValue > 0)
        {
            var po = await _purchasing.GetOrder(grn.PurchaseOrderId, ct);
            var rate = po?.ExchangeRate ?? 1m;
            var baseValue = Math.Round(grn.TotalValue * rate, 4);
            _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                $"Goods received — {grn.GrnNumber}",
                grn.GrnNumber,
                [new("Asset", baseValue, 0), new("Liability", 0, baseValue)],
                ct);
        }

        return NoContent();
    }

    [HttpGet("orders/{id:guid}/match")]
    public async Task<IActionResult> GetThreeWayMatch(Guid id, CancellationToken ct)
    {
        var match = await _purchasing.GetThreeWayMatch(id, ct);
        return match is null ? NotFound() : Ok(match);
    }

    [HttpGet("reports/ap-aging")]
    public async Task<IActionResult> GetApAging(CancellationToken ct) => Ok(await _purchasing.GetApAging(ct));

    // ── Debit Notes ───────────────────────────────────────────────────────────

    [HttpGet("debit-notes")]
    public async Task<IActionResult> GetDebitNotes(CancellationToken ct) => Ok(await _purchasing.GetDebitNotes(ct));

    [HttpPost("debit-notes")]
    public async Task<IActionResult> CreateDebitNote([FromBody] CreateDebitNoteRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateDebitNote(_tenant.TenantId, request, ct) });

    [HttpPost("debit-notes/{id:guid}/approve")]
    public async Task<IActionResult> ApproveDebitNote(Guid id, CancellationToken ct)
    {
        await _purchasing.ApproveDebitNote(id, ct);
        return NoContent();
    }

    // ── Purchase Requisitions ─────────────────────────────────────────────────

    [HttpGet("requisitions")]
    public async Task<IActionResult> GetRequisitions(CancellationToken ct) => Ok(await _purchasing.GetRequisitions(ct));

    [HttpGet("requisitions/{id:guid}")]
    public async Task<IActionResult> GetRequisition(Guid id, CancellationToken ct)
    {
        var r = await _purchasing.GetRequisition(id, ct);
        return r is null ? NotFound() : Ok(r);
    }

    [HttpPost("requisitions")]
    public async Task<IActionResult> CreateRequisition([FromBody] CreateRequisitionRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateRequisition(_tenant.TenantId, request, ct) });

    [HttpPost("requisitions/{id:guid}/submit")]
    public async Task<IActionResult> SubmitRequisition(Guid id, CancellationToken ct) { await _purchasing.SubmitRequisition(id, ct); return NoContent(); }

    [HttpPost("requisitions/{id:guid}/approve")]
    public async Task<IActionResult> ApproveRequisition(Guid id, CancellationToken ct) { await _purchasing.ApproveRequisition(id, ct); return NoContent(); }

    [HttpPost("requisitions/{id:guid}/reject")]
    public async Task<IActionResult> RejectRequisition(Guid id, [FromBody] RejectRequisitionRequest request, CancellationToken ct) { await _purchasing.RejectRequisition(id, request.Reason, ct); return NoContent(); }

    [HttpPost("requisitions/{id:guid}/convert")]
    public async Task<IActionResult> ConvertRequisitionToPo(Guid id, CancellationToken ct)
        => Ok(new { poId = await _purchasing.ConvertRequisitionToPo(id, ct) });

    // Landed Costs
    [HttpGet("orders/{id:guid}/landed-costs")]
    public async Task<IActionResult> GetLandedCosts(Guid id, CancellationToken ct) => Ok(await _purchasing.GetLandedCosts(id, ct));

    [HttpGet("orders/{id:guid}/landed-costs/summary")]
    public async Task<IActionResult> GetLandedCostSummary(Guid id, CancellationToken ct) => Ok(await _purchasing.GetLandedCostSummary(id, ct));

    [HttpPost("orders/{id:guid}/landed-costs")]
    public async Task<IActionResult> AddLandedCost(Guid id, [FromBody] CreateLandedCostRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.AddLandedCost(_tenant.TenantId, request with { PoId = id }, ct) });

    [HttpPut("landed-costs/{id:guid}")]
    public async Task<IActionResult> UpdateLandedCost(Guid id, [FromBody] UpdateLandedCostRequest request, CancellationToken ct)
    {
        await _purchasing.UpdateLandedCost(id, request, ct);
        return NoContent();
    }

    [HttpDelete("landed-costs/{id:guid}")]
    public async Task<IActionResult> DeleteLandedCost(Guid id, CancellationToken ct)
    {
        await _purchasing.DeleteLandedCost(id, ct);
        return NoContent();
    }

    // ── Supplier Ratings ──────────────────────────────────────────────────────

    [HttpGet("suppliers/{id:guid}/ratings")]
    public async Task<IActionResult> GetSupplierRatings(Guid id, CancellationToken ct) => Ok(await _purchasing.GetSupplierRatings(id, ct));

    [HttpPost("suppliers/{id:guid}/ratings")]
    public async Task<IActionResult> RateSupplier(Guid id, [FromBody] RateSupplierBody body, CancellationToken ct)
    {
        await _purchasing.RateSupplier(_tenant.TenantId, new CreateSupplierRatingRequest(id, body.SupplierName, body.GrnId, body.GrnNumber, body.Score, body.Comment), ct);
        return NoContent();
    }

    // ── Payment Schedules ─────────────────────────────────────────────────────

    [HttpGet("payment-schedules")]
    public async Task<IActionResult> GetPaymentSchedules(CancellationToken ct) => Ok(await _purchasing.GetPaymentSchedules(ct));

    [HttpPost("payment-schedules")]
    public async Task<IActionResult> CreatePaymentSchedule([FromBody] CreatePaymentScheduleRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreatePaymentSchedule(_tenant.TenantId, request, ct) });

    [HttpPost("payment-schedules/{id:guid}/pay")]
    public async Task<IActionResult> MarkSchedulePaid(Guid id, CancellationToken ct) { await _purchasing.MarkSchedulePaid(id, ct); return NoContent(); }

    [HttpPost("payment-schedules/{id:guid}/cancel")]
    public async Task<IActionResult> CancelPaymentSchedule(Guid id, CancellationToken ct) { await _purchasing.CancelPaymentSchedule(id, ct); return NoContent(); }

    // ── Purchase Budgets ──────────────────────────────────────────────────────

    [HttpGet("budgets")]
    public async Task<IActionResult> GetBudgets([FromQuery] int year, CancellationToken ct) => Ok(await _purchasing.GetBudgets(year, ct));

    [HttpGet("budgets/summary")]
    public async Task<IActionResult> GetBudgetSummary([FromQuery] int year, CancellationToken ct) => Ok(await _purchasing.GetBudgetSummary(year, ct));

    [HttpPost("budgets")]
    public async Task<IActionResult> CreateBudget([FromBody] CreatePurchaseBudgetRequest request, CancellationToken ct)
        => Ok(new { id = await _purchasing.CreateBudget(_tenant.TenantId, request, ct) });

    [HttpPut("budgets/{id:guid}")]
    public async Task<IActionResult> UpdateBudget(Guid id, [FromBody] UpdateBudgetBody body, CancellationToken ct)
    {
        await _purchasing.UpdateBudget(id, body.Amount, body.Notes, ct);
        return NoContent();
    }

    [HttpDelete("budgets/{id:guid}")]
    public async Task<IActionResult> DeleteBudget(Guid id, CancellationToken ct) { await _purchasing.DeleteBudget(id, ct); return NoContent(); }

    // ── PO Acknowledgement ────────────────────────────────────────────────────

    [HttpPost("orders/{id:guid}/acknowledge")]
    public async Task<IActionResult> AcknowledgePo(Guid id, [FromBody] AcknowledgePoBody body, CancellationToken ct)
    {
        await _purchasing.AcknowledgePo(id, body.Note, ct);
        return NoContent();
    }
}

public record RejectRequisitionRequest(string Reason);
public record RateSupplierBody(string SupplierName, Guid? GrnId, string GrnNumber, int Score, string? Comment);
public record UpdateBudgetBody(decimal Amount, string? Notes);
public record AcknowledgePoBody(string? Note);
