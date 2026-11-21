using ERP.Api.Documents;
using ERP.BuildingBlocks.Identity;
using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.Finance.Application;
using ERP.Modules.Inventory.Application;
using ERP.Platform.Email;
using ERP.Modules.Purchasing.Application;
using ERP.Modules.Sales.Application;
using ERP.Modules.Workflows.Application;
using ERP.Platform.Authorization;
using ERP.Platform.Notifications;
using ERP.Platform.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize]
[RequireModule("SALES")]
[RequirePermission("Sales.View")]
public class SalesController : ControllerBase
{
    private readonly ISalesService _sales;
    private readonly IInventoryService _inventory;
    private readonly IFinanceService _finance;
    private readonly IPurchasingService _purchasing;
    private readonly ITenantContext _tenant;
    private readonly ICurrentUserContext _currentUser;
    private readonly INotificationService _notifications;
    private readonly IWorkflowsService _workflows;
    private readonly InvoicePdfBuilder _invoicePdf;
    private readonly InvoiceEmailSender _invoiceEmail;
    private readonly QuotationPdfBuilder _quotationPdf;
    private readonly SalesOrderPdfBuilder _salesOrderPdf;
    private readonly DeliveryNotePdfBuilder _deliveryNotePdf;
    private readonly CustomerStatementPdfBuilder _customerStatementPdf;
    private readonly IEmailTemplateService _emailTemplates;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<SalesController> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IUserService _userService;

    public SalesController(ISalesService sales, IInventoryService inventory, IFinanceService finance,
        IPurchasingService purchasing, ITenantContext tenant, ICurrentUserContext currentUser,
        INotificationService notifications, IWorkflowsService workflows, InvoicePdfBuilder invoicePdf,
        InvoiceEmailSender invoiceEmail, QuotationPdfBuilder quotationPdf, SalesOrderPdfBuilder salesOrderPdf,
        DeliveryNotePdfBuilder deliveryNotePdf, CustomerStatementPdfBuilder customerStatementPdf,
        IEmailTemplateService emailTemplates, IEmailSender emailSender, ILogger<SalesController> logger,
        IServiceScopeFactory scopeFactory, IUserService userService)
    {
        _sales = sales; _inventory = inventory; _finance = finance; _purchasing = purchasing;
        _tenant = tenant; _currentUser = currentUser; _notifications = notifications;
        _workflows = workflows;
        _invoicePdf = invoicePdf; _invoiceEmail = invoiceEmail;
        _quotationPdf = quotationPdf; _salesOrderPdf = salesOrderPdf;
        _deliveryNotePdf = deliveryNotePdf; _customerStatementPdf = customerStatementPdf;
        _emailTemplates = emailTemplates; _emailSender = emailSender; _logger = logger;
        _scopeFactory = scopeFactory; _userService = userService;
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken ct) => Ok(await _sales.GetOrders(ct));

    [HttpGet("orders/{id:guid}")]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await _sales.GetOrder(id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("orders")]
    public async Task<IActionResult> CreateOrder([FromBody] CreateSalesOrderRequest request, CancellationToken ct)
    {
        var id = await _sales.CreateOrder(_tenant.TenantId, request, ct);
        _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
            $"New sales order from {request.CustomerName}",
            $"SO created for {request.CustomerName} with {request.Lines.Count} line(s).",
            "/sales/orders", NotificationCategory.NewSalesOrder, ct);
        return Ok(new { id });
    }

    public record SubmitOrderRequest(bool OverrideCreditLimit = false);
    public record CreateDunningNoticeRequest(Guid InvoiceId);

    [HttpPost("orders/{id:guid}/submit")]
    public async Task<IActionResult> SubmitOrder(Guid id, [FromBody] SubmitOrderRequest? body, CancellationToken ct)
    {
        var order = await _sales.GetOrder(id, ct);
        try { await _sales.SubmitOrder(id, body?.OverrideCreditLimit ?? false, ct); }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("CREDIT_LIMIT_EXCEEDED|"))
        {
            var parts = ex.Message.Split('|');
            return UnprocessableEntity(new {
                code = "CREDIT_LIMIT_EXCEEDED",
                creditLimit = decimal.Parse(parts[1]),
                outstanding = decimal.Parse(parts[2]),
                orderTotal = decimal.Parse(parts[3])
            });
        }
        if (order is not null)
        {
            var total = order.Lines.Sum(l => l.Qty * l.UnitPrice);
            _ = _workflows.StartWorkflow(_tenant.TenantId, "SalesOrder", id, total, _currentUser.UserId, order?.SoNumber, ct);
        }
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/reject")]
    [RequirePermission("Sales.Approve")]
    public async Task<IActionResult> RejectOrder(Guid id, [FromBody] RejectSoRequest request, CancellationToken ct)
    {
        await _sales.RejectOrder(id, request.Reason, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/confirm")]
    [RequirePermission("Sales.Approve")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken ct)
    {
        var order = await _sales.GetOrder(id, ct);
        await _sales.ConfirmOrder(id, ct);

        if (order is not null && !string.IsNullOrWhiteSpace(order.CustomerEmail))
            _ = SendSalesOrderEmailAsync(order, ct);

        return NoContent();
    }

    private async Task SendSalesOrderEmailAsync(SalesOrderDto order, CancellationToken ct)
    {
        try
        {
            var (subject, body) = await _emailTemplates.Render(
                _tenant.TenantId,
                EmailTemplateCatalog.SalesOrderConfirmed,
                new Dictionary<string, string>
                {
                    ["CustomerName"] = order.CustomerName,
                    ["SoNumber"]     = order.SoNumber,
                    ["OrderDate"]    = order.OrderDate.ToString("dd MMM yyyy"),
                },
                ct);

            await _emailSender.SendAsync(order.CustomerEmail!, subject, body, ct,
                context: "sales.order_confirmed");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send confirmation email for SO {SoNumber}.", order.SoNumber);
        }
    }

    [HttpPost("orders/{id:guid}/fulfill")]
    public async Task<IActionResult> Fulfill(Guid id, CancellationToken ct)
    {
        var order = await _sales.GetOrder(id, ct);
        if (order is null) return NotFound();

        // Create stock-out movement for each line and check low-stock
        foreach (var line in order.Lines)
        {
            try
            {
                await _inventory.AdjustStock(line.ProductId, new AdjustStockRequest("Out", line.Qty, $"Fulfilled via {order.SoNumber}"), ct);
                var product = await _inventory.GetById(line.ProductId, ct);
                if (product is not null && product.CurrentStock <= product.ReorderLevel)
                {
                    var level = product.CurrentStock == 0 ? "out of stock" : $"low ({product.CurrentStock} {product.Unit} left, reorder at {product.ReorderLevel})";
                    _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                        $"Stock alert: {product.Name}",
                        $"{product.Name} is {level} after fulfilling {order.SoNumber}.",
                        "/inventory/products", NotificationCategory.LowStock, ct);
                }
            }
            catch { /* product may not exist in inventory — skip */ }
        }

        await _sales.FulfillOrder(id, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/partial-fulfill")]
    public async Task<IActionResult> PartialFulfill(Guid id, [FromBody] PartialFulfillOrderRequest request, CancellationToken ct)
    {
        var order = await _sales.GetOrder(id, ct);
        if (order is null) return NotFound();
        foreach (var req in request.Lines)
        {
            var line = order.Lines.FirstOrDefault(l => l.Id == req.LineId);
            if (line is null) continue;
            try { await _inventory.AdjustStock(line.ProductId, new AdjustStockRequest("Out", req.FulfilledQty, $"Partial fulfill via {order.SoNumber}"), ct); }
            catch { }
        }
        await _sales.PartialFulfillOrder(id, request, ct);
        return NoContent();
    }

    [HttpPost("orders/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _sales.CancelOrder(id, ct);
        return NoContent();
    }

    // Quotations
    [HttpGet("quotations")]
    public async Task<IActionResult> GetQuotations(CancellationToken ct) => Ok(await _sales.GetQuotations(ct));

    [HttpGet("quotations/{id:guid}")]
    public async Task<IActionResult> GetQuotation(Guid id, CancellationToken ct)
    {
        var q = await _sales.GetQuotation(id, ct);
        return q is null ? NotFound() : Ok(q);
    }

    [HttpPost("quotations")]
    public async Task<IActionResult> CreateQuotation([FromBody] CreateQuotationRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateQuotation(_tenant.TenantId, request, ct) });

    [HttpPost("quotations/{id:guid}/send")]
    public async Task<IActionResult> SendQuotation(Guid id, CancellationToken ct)
    {
        var quotation = await _sales.GetQuotation(id, ct);
        await _sales.SendQuotation(id, ct);

        if (quotation is not null && !string.IsNullOrWhiteSpace(quotation.CustomerEmail))
            _ = SendQuotationEmailAsync(quotation, ct);

        return NoContent();
    }

    private async Task SendDunningEmailAsync(CustomerInvoiceDto inv, int level, Guid tenantId)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var emailTemplates = scope.ServiceProvider.GetRequiredService<IEmailTemplateService>();
            var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

            var levelLabel = level switch { 1 => "First Reminder", 2 => "Second Reminder", _ => "Final Notice" };
            var balance = inv.TotalAmount - inv.AmountPaid;
            var dueDate = inv.DueDate.HasValue ? inv.DueDate.Value.ToString("dd MMM yyyy") : "—";
            var daysOverdue = inv.DueDate.HasValue ? Math.Max(0, (DateTime.UtcNow.Date - inv.DueDate.Value.Date).Days) : 0;

            var (subject, body) = await emailTemplates.Render(
                tenantId,
                EmailTemplateCatalog.DunningNotice,
                new Dictionary<string, string>
                {
                    ["CustomerName"]      = inv.CustomerName,
                    ["InvoiceNumber"]     = inv.InvoiceNumber,
                    ["DueDate"]           = dueDate,
                    ["DaysOverdue"]       = daysOverdue.ToString(),
                    ["OutstandingAmount"] = $"₹{balance:N2}",
                    ["LevelLabel"]        = levelLabel,
                },
                CancellationToken.None);

            await emailSender.SendAsync(inv.CustomerEmail!, subject, body, CancellationToken.None, context: "sales.dunning");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send dunning email for invoice {InvoiceId}.", inv.Id);
        }
    }

    private async Task SendQuotationEmailAsync(SalesQuotationDto q, CancellationToken ct)
    {
        try
        {
            var (subject, body) = await _emailTemplates.Render(
                _tenant.TenantId,
                EmailTemplateCatalog.QuotationSent,
                new Dictionary<string, string>
                {
                    ["CustomerName"] = q.CustomerName,
                    ["QuoteNumber"]  = q.QuoteNumber,
                    ["QuoteDate"]    = q.QuoteDate.ToString("dd MMM yyyy"),
                    ["ValidUntil"]   = q.ExpiryDate.HasValue ? q.ExpiryDate.Value.ToString("dd MMM yyyy") : "",
                },
                ct);

            await _emailSender.SendAsync(q.CustomerEmail!, subject, body, ct,
                context: "sales.quotation_sent");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send quotation email for {QuoteNumber}.", q.QuoteNumber);
        }
    }

    [HttpPost("quotations/{id:guid}/accept")]
    public async Task<IActionResult> AcceptQuotation(Guid id, CancellationToken ct)
    {
        var q = await _sales.GetQuotation(id, ct);
        await _sales.AcceptQuotation(id, ct);
        if (q is not null)
            _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                $"Quotation accepted: {q.QuoteNumber}",
                $"{q.CustomerName} accepted quotation {q.QuoteNumber}.",
                "/sales/quotations", NotificationCategory.QuotationAccepted, ct);
        return NoContent();
    }

    [HttpPost("quotations/{id:guid}/reject")]
    public async Task<IActionResult> RejectQuotation(Guid id, CancellationToken ct)
    { await _sales.RejectQuotation(id, ct); return NoContent(); }

    [HttpPost("quotations/{id:guid}/convert")]
    public async Task<IActionResult> ConvertQuotationToOrder(Guid id, CancellationToken ct)
        => Ok(new { id = await _sales.ConvertQuotationToOrder(id, ct) });

    [HttpGet("quotations/{id:guid}/pdf")]
    public async Task<IActionResult> GetQuotationPdf(Guid id, CancellationToken ct)
    {
        var result = await _quotationPdf.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, quoteNumber) = result.Value;
        return File(pdf, "application/pdf", $"{quoteNumber}.pdf");
    }

    [HttpGet("orders/{id:guid}/pdf")]
    public async Task<IActionResult> GetSalesOrderPdf(Guid id, CancellationToken ct)
    {
        var result = await _salesOrderPdf.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, soNumber) = result.Value;
        return File(pdf, "application/pdf", $"{soNumber}.pdf");
    }

    // Customer master
    [HttpGet("customers")]
    public async Task<IActionResult> GetCustomers(CancellationToken ct) => Ok(await _sales.GetCustomers(ct));

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateCustomer(_tenant.TenantId, request, ct) });

    [HttpPut("customers/{id:guid}")]
    public async Task<IActionResult> UpdateCustomer(Guid id, [FromBody] UpdateCustomerRequest request, CancellationToken ct)
    {
        await _sales.UpdateCustomer(id, request, ct);
        return NoContent();
    }

    [HttpDelete("customers/{id:guid}")]
    public async Task<IActionResult> DeleteCustomer(Guid id, CancellationToken ct)
    {
        await _sales.DeleteCustomer(id, ct);
        return NoContent();
    }

    // Customer invoices (AR)
    [HttpGet("invoices")]
    public async Task<IActionResult> GetInvoices(CancellationToken ct) => Ok(await _sales.GetInvoices(ct));

    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> GetInvoice(Guid id, CancellationToken ct)
    {
        var inv = await _sales.GetInvoice(id, ct);
        return inv is null ? NotFound() : Ok(inv);
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateCustomerInvoiceRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateInvoice(_tenant.TenantId, request, ct) });

    [HttpPost("invoices/{id:guid}/pay")]
    public async Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordInvoicePaymentRequest request, CancellationToken ct)
    {
        var inv = await _sales.GetInvoice(id, ct);
        await _sales.RecordInvoicePayment(id, request, ct);

        // Auto-post: DR Cash/Bank (Asset), CR Sales Revenue (Revenue)
        // Convert to base currency using the SO's exchange rate.
        if (inv is not null)
        {
            var so = await _sales.GetOrder(inv.SoId, ct);
            var rate = so?.ExchangeRate ?? 1m;
            var baseAmount = Math.Round(request.Amount * rate, 4);
            _ = _finance.TryPostAutoJournalAsync(_tenant.TenantId,
                $"Payment received — {inv.InvoiceNumber}",
                inv.InvoiceNumber,
                [new("Asset", baseAmount, 0), new("Revenue", 0, baseAmount)],
                ct);
        }

        return NoContent();
    }

    [HttpGet("customers/{id:guid}/statement")]
    public async Task<IActionResult> GetCustomerStatement(Guid id, CancellationToken ct)
    {
        var stmt = await _sales.GetCustomerStatement(id, ct);
        return stmt is null ? NotFound() : Ok(stmt);
    }

    [HttpGet("customers/{id:guid}/statement/pdf")]
    public async Task<IActionResult> GetCustomerStatementPdf(Guid id, CancellationToken ct)
    {
        var result = await _customerStatementPdf.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, customerName) = result.Value;
        var safeName = string.Concat(customerName.Split(Path.GetInvalidFileNameChars()));
        return File(pdf, "application/pdf", $"Statement-{safeName}.pdf");
    }

    // Delivery
    [HttpGet("deliveries")]
    public async Task<IActionResult> GetDeliveries(CancellationToken ct) => Ok(await _sales.GetDeliveries(ct));

    [HttpGet("deliveries/{id:guid}")]
    public async Task<IActionResult> GetDelivery(Guid id, CancellationToken ct)
    {
        var d = await _sales.GetDelivery(id, ct);
        return d is null ? NotFound() : Ok(d);
    }

    [HttpPost("deliveries")]
    public async Task<IActionResult> CreateDelivery([FromBody] CreateDeliveryRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateDelivery(_tenant.TenantId, request, ct) });

    [HttpPost("deliveries/{id:guid}/dispatch")]
    public async Task<IActionResult> DispatchDelivery(Guid id, [FromBody] DispatchRequest request, CancellationToken ct)
    {
        await _sales.DispatchDelivery(id, request.TrackingNumber, ct);
        return NoContent();
    }

    [HttpPost("deliveries/{id:guid}/deliver")]
    public async Task<IActionResult> DeliverDelivery(Guid id, CancellationToken ct)
    {
        var delivery = await _sales.GetDelivery(id, ct);
        if (delivery is null) return NotFound();

        foreach (var line in delivery.Lines ?? [])
        {
            if (line.DeliveredQty <= 0) continue;
            try
            {
                await _inventory.AdjustStock(line.ProductId,
                    new AdjustStockRequest("Out", line.DeliveredQty, $"Delivered via {delivery.DeliveryNumber}"), ct);
                var product = await _inventory.GetById(line.ProductId, ct);
                if (product is not null && product.CurrentStock <= product.ReorderLevel)
                {
                    var level = product.CurrentStock == 0 ? "out of stock" : $"low ({product.CurrentStock} {product.Unit} left)";
                    _ = _notifications.Create(_tenant.TenantId, _currentUser.UserId,
                        $"Stock alert: {product.Name}",
                        $"{product.Name} is {level} after delivery {delivery.DeliveryNumber}.",
                        "/inventory/products", NotificationCategory.LowStock, ct);
                }
            }
            catch { /* product not in inventory — skip */ }
        }

        await _sales.DeliverDelivery(id, ct);
        return NoContent();
    }

    [HttpPost("deliveries/{id:guid}/cancel")]
    public async Task<IActionResult> CancelDelivery(Guid id, CancellationToken ct)
    {
        await _sales.CancelDelivery(id, ct);
        return NoContent();
    }

    [HttpGet("deliveries/{id:guid}/pdf")]
    public async Task<IActionResult> GetDeliveryNotePdf(Guid id, CancellationToken ct)
    {
        var result = await _deliveryNotePdf.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, deliveryNumber) = result.Value;
        return File(pdf, "application/pdf", $"{deliveryNumber}.pdf");
    }

    // Commissions
    [HttpGet("commissions")]
    public async Task<IActionResult> GetCommissions(CancellationToken ct) => Ok(await _sales.GetCommissions(ct));

    [HttpPost("commissions")]
    public async Task<IActionResult> CreateCommission([FromBody] CreateSalesCommissionRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateCommission(_tenant.TenantId, request, ct) });

    [HttpPost("commissions/{id:guid}/approve")]
    public async Task<IActionResult> ApproveCommission(Guid id, CancellationToken ct)
    {
        await _sales.ApproveCommission(id, ct);
        return NoContent();
    }

    [HttpPost("commissions/{id:guid}/pay")]
    public async Task<IActionResult> PayCommission(Guid id, CancellationToken ct)
    {
        await _sales.PayCommission(id, ct);
        return NoContent();
    }

    [HttpGet("invoices/{id:guid}/pdf")]
    public async Task<IActionResult> GetInvoicePdf(Guid id, CancellationToken ct)
    {
        var result = await _invoicePdf.Build(id, ct);
        if (result is null) return NotFound();
        var (pdf, invoiceNumber, _) = result.Value;
        return File(pdf, "application/pdf", $"{invoiceNumber}.pdf");
    }

    [HttpPost("invoices/{id:guid}/email")]
    public async Task<IActionResult> EmailInvoice(Guid id, CancellationToken ct)
    {
        try
        {
            await _invoiceEmail.Send(id, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // ── Credit Notes ──────────────────────────────────────────────────────────

    [HttpGet("credit-notes")]
    public async Task<IActionResult> GetCreditNotes(CancellationToken ct) => Ok(await _sales.GetCreditNotes(ct));

    [HttpPost("credit-notes")]
    public async Task<IActionResult> CreateCreditNote([FromBody] CreateCreditNoteRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateCreditNote(_tenant.TenantId, request, ct) });

    [HttpPost("credit-notes/{id:guid}/approve")]
    public async Task<IActionResult> ApproveCreditNote(Guid id, CancellationToken ct)
    {
        await _sales.ApproveCreditNote(id, ct);
        return NoContent();
    }

    // ── Support Tickets ───────────────────────────────────────────────────────

    [HttpGet("tickets")]
    public async Task<IActionResult> GetTickets(CancellationToken ct) => Ok(await _sales.GetTickets(ct));

    [HttpGet("tickets/{id:guid}")]
    public async Task<IActionResult> GetTicket(Guid id, CancellationToken ct)
    {
        var ticket = await _sales.GetTicket(id, ct);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpPost("tickets")]
    public async Task<IActionResult> CreateTicket([FromBody] CreateTicketRequest request, CancellationToken ct)
        => Ok(new { id = await _sales.CreateTicket(_tenant.TenantId, request, ct) });

    [HttpPost("tickets/{id:guid}/assign")]
    public async Task<IActionResult> AssignTicket(Guid id, [FromBody] AssignTicketRequest request, CancellationToken ct)
    {
        await _sales.AssignTicket(id, request.AssignedTo, ct);
        var ticket = await _sales.GetTicket(id, ct);
        if (ticket is not null)
        {
            var assignerName = _currentUser.DisplayName ?? "A team member";
            var ticketUrl    = $"{Request.Scheme}://{Request.Host}/sales/tickets";
            _ = SendTicketNotificationAsync(ticket, request.AssignedTo, assignerName,
                $"Ticket {ticket.TicketNumber} assigned to you",
                $"{assignerName} assigned ticket {ticket.TicketNumber} ({ticket.Subject}) to you.",
                EmailTemplateCatalog.TicketAssigned,
                new Dictionary<string, string>
                {
                    ["AssigneeName"] = request.AssignedTo,
                    ["AssignedBy"]   = assignerName,
                    ["Priority"]     = ticket.Priority,
                    ["UpdateType"]   = "Assigned",
                    ["Status"]       = ticket.Status,
                    ["Comment"]      = "",
                    ["UpdatedBy"]    = assignerName,
                    ["TicketUrl"]    = ticketUrl,
                },
                _tenant.TenantId);
        }
        return NoContent();
    }

    [HttpPost("tickets/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveTicket(Guid id, CancellationToken ct)
    {
        await _sales.ResolveTicket(id, ct);
        var ticket = await _sales.GetTicket(id, ct);
        if (ticket?.AssignedTo is not null)
        {
            var resolverName = _currentUser.DisplayName ?? "A team member";
            var ticketUrl    = $"{Request.Scheme}://{Request.Host}/sales/tickets";
            _ = SendTicketNotificationAsync(ticket, ticket.AssignedTo, resolverName,
                $"Ticket {ticket.TicketNumber} resolved",
                $"Ticket {ticket.TicketNumber} ({ticket.Subject}) has been marked as resolved.",
                EmailTemplateCatalog.TicketUpdated,
                new Dictionary<string, string>
                {
                    ["RecipientName"] = ticket.AssignedTo,
                    ["UpdateType"]    = "Resolved",
                    ["Status"]        = "Resolved",
                    ["Comment"]       = "",
                    ["UpdatedBy"]     = resolverName,
                    ["TicketUrl"]     = ticketUrl,
                },
                _tenant.TenantId);
        }
        return NoContent();
    }

    [HttpPost("tickets/{id:guid}/close")]
    public async Task<IActionResult> CloseTicket(Guid id, CancellationToken ct)
    {
        await _sales.CloseTicket(id, ct);
        return NoContent();
    }

    [HttpPost("tickets/{id:guid}/reopen")]
    public async Task<IActionResult> ReopenTicket(Guid id, CancellationToken ct)
    {
        await _sales.ReopenTicket(id, ct);
        return NoContent();
    }

    [HttpPost("tickets/{id:guid}/comments")]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] AddCommentRequest request, CancellationToken ct)
    {
        await _sales.AddComment(_tenant.TenantId, id, request.Author, request.Content, ct);
        var ticket = await _sales.GetTicket(id, ct);
        if (ticket?.AssignedTo is not null && ticket.AssignedTo != request.Author)
        {
            var ticketUrl = $"{Request.Scheme}://{Request.Host}/sales/tickets";
            _ = SendTicketNotificationAsync(ticket, ticket.AssignedTo, request.Author,
                $"New comment on ticket {ticket.TicketNumber}",
                $"{request.Author} added a comment on ticket {ticket.TicketNumber} ({ticket.Subject}).",
                EmailTemplateCatalog.TicketUpdated,
                new Dictionary<string, string>
                {
                    ["RecipientName"] = ticket.AssignedTo,
                    ["UpdateType"]    = "New comment",
                    ["Status"]        = ticket.Status,
                    ["Comment"]       = request.Content,
                    ["UpdatedBy"]     = request.Author,
                    ["TicketUrl"]     = ticketUrl,
                },
                _tenant.TenantId);
        }
        return NoContent();
    }

    [HttpPost("tickets/{id:guid}/escalate")]
    public async Task<IActionResult> EscalateTicket(Guid id, CancellationToken ct)
    {
        await _sales.EscalateTicket(id, ct);
        var ticket = await _sales.GetTicket(id, ct);
        if (ticket?.AssignedTo is not null)
        {
            var escalatorName = _currentUser.DisplayName ?? "A team member";
            var ticketUrl     = $"{Request.Scheme}://{Request.Host}/sales/tickets";
            _ = SendTicketNotificationAsync(ticket, ticket.AssignedTo, escalatorName,
                $"Ticket {ticket.TicketNumber} escalated",
                $"Ticket {ticket.TicketNumber} ({ticket.Subject}) has been escalated (level {ticket.EscalationLevel}).",
                EmailTemplateCatalog.TicketUpdated,
                new Dictionary<string, string>
                {
                    ["RecipientName"] = ticket.AssignedTo,
                    ["UpdateType"]    = $"Escalated to level {ticket.EscalationLevel}",
                    ["Status"]        = ticket.Status,
                    ["Comment"]       = "",
                    ["UpdatedBy"]     = escalatorName,
                    ["TicketUrl"]     = ticketUrl,
                },
                _tenant.TenantId);
        }
        return NoContent();
    }

    private async Task SendTicketNotificationAsync(
        SupportTicketDetailDto ticket, string assigneeName, string actorName,
        string notifTitle, string notifBody,
        string templateCode, Dictionary<string, string> extraVars,
        Guid tenantId)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var userService    = scope.ServiceProvider.GetRequiredService<IUserService>();
            var notifications  = scope.ServiceProvider.GetRequiredService<INotificationService>();
            var emailTemplates = scope.ServiceProvider.GetRequiredService<IEmailTemplateService>();
            var emailSender    = scope.ServiceProvider.GetRequiredService<IEmailSender>();

            var orgUsers = await userService.GetForOrganisation(tenantId, CancellationToken.None);
            var assignee = orgUsers.FirstOrDefault(u =>
                $"{u.FirstName} {u.LastName}".Equals(assigneeName, StringComparison.OrdinalIgnoreCase));
            if (assignee is null) return;

            await notifications.Create(tenantId, assignee.Id,
                notifTitle, notifBody, "/sales/tickets", NotificationCategory.TicketAssigned,
                CancellationToken.None);

            var vars = new Dictionary<string, string>(extraVars)
            {
                ["TicketNumber"] = ticket.TicketNumber,
                ["CustomerName"] = ticket.CustomerName,
                ["Subject"]      = ticket.Subject,
            };

            var (subject, body) = await emailTemplates.Render(
                tenantId, templateCode, vars, CancellationToken.None);

            await emailSender.SendAsync(assignee.Email, subject, body,
                CancellationToken.None, context: "sales.tickets");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send ticket notification for {TicketNumber}.", ticket.TicketNumber);
        }
    }

    // ── Sales Returns ─────────────────────────────────────────────────────────

    [HttpGet("returns")]
    public async Task<IActionResult> GetReturns(CancellationToken ct) => Ok(await _sales.GetReturns(ct));

    [HttpPost("returns")]
    public async Task<IActionResult> CreateReturn([FromBody] CreateSalesReturnRequest request, CancellationToken ct)
    {
        var id = await _sales.CreateReturn(_tenant.TenantId, request, ct);
        return CreatedAtAction(nameof(GetReturns), new { id }, new { id });
    }

    [HttpPost("returns/{id:guid}/approve")]
    public async Task<IActionResult> ApproveReturn(Guid id, CancellationToken ct)
    {
        await _sales.ApproveReturn(id, ct);
        return NoContent();
    }

    [HttpPost("returns/{id:guid}/receive")]
    public async Task<IActionResult> ReceiveReturn(Guid id, CancellationToken ct)
    {
        var ret = (await _sales.GetReturns(ct)).FirstOrDefault(r => r.Id == id);
        if (ret is not null)
        {
            foreach (var line in ret.Lines)
            {
                try { await _inventory.AdjustStock(line.ProductId, new AdjustStockRequest("In", line.Qty, $"Sales return {ret.ReturnNumber}"), ct); }
                catch { }
            }
        }
        await _sales.ReceiveReturn(id, ct);
        return NoContent();
    }

    [HttpPost("returns/{id:guid}/cancel")]
    public async Task<IActionResult> CancelReturn(Guid id, CancellationToken ct)
    {
        await _sales.CancelReturn(id, ct);
        return NoContent();
    }

    // ── Dunning ───────────────────────────────────────────────────────────────

    [HttpGet("dunning/overdue")]
    public async Task<IActionResult> GetOverdueInvoices(CancellationToken ct) => Ok(await _sales.GetOverdueInvoices(ct));

    [HttpGet("dunning/notices")]
    public async Task<IActionResult> GetDunningNotices(CancellationToken ct) => Ok(await _sales.GetDunningNotices(ct));

    [HttpPost("dunning/notices")]
    public async Task<IActionResult> CreateDunningNotice([FromBody] CreateDunningNoticeRequest request, CancellationToken ct)
    {
        var id = await _sales.CreateDunningNotice(_tenant.TenantId, request.InvoiceId, ct);

        // Capture data while request scope is alive before firing off background task
        var inv = await _sales.GetInvoice(request.InvoiceId, ct);
        var notices = await _sales.GetDunningNotices(ct);
        var notice = notices.FirstOrDefault(n => n.Id == id);

        if (inv is not null && !string.IsNullOrWhiteSpace(inv.CustomerEmail) && notice is not null)
            _ = SendDunningEmailAsync(inv, notice.Level, _tenant.TenantId);

        return CreatedAtAction(nameof(GetDunningNotices), new { id }, new { id });
    }

    // ── GST Summary ───────────────────────────────────────────────────────────

    [HttpGet("gst-summary")]
    public async Task<IActionResult> GetGstSummary([FromQuery] int year, [FromQuery] int month, CancellationToken ct)
    {
        // Base GST summary (output tax from sales)
        var summary = await _sales.GetGstSummary(year, month, ct);

        // Add input tax from purchase orders with invoices in the same period
        var from = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = from.AddMonths(1);

        var supplierInvoices = await _purchasing.GetInvoices(ct);
        var invoicesInPeriod = supplierInvoices
            .Where(i => i.InvoiceDate >= from && i.InvoiceDate < to)
            .ToList();

        var poIdsInPeriod = invoicesInPeriod.Select(i => i.PoId).Distinct().ToList();
        var allOrders = await _purchasing.GetOrders(ct);
        var ordersInPeriod = allOrders.Where(o => poIdsInPeriod.Contains(o.Id)).ToList();

        var inputTax = ordersInPeriod
            .SelectMany(o => o.Lines)
            .Sum(l => Math.Round(l.OrderedQty * l.UnitPrice * l.TaxRatePercent / 100m, 2));

        // Reconstruct with real inputTax
        var netTax = summary.OutputTax - inputTax;
        var updated = summary with { InputTax = inputTax, NetTaxPayable = netTax };
        return Ok(updated);
    }

    // ── Price Lists ───────────────────────────────────────────────────────────

    [HttpGet("price-lists")]
    public async Task<IActionResult> GetPriceLists(CancellationToken ct) => Ok(await _sales.GetPriceLists(ct));

    [HttpGet("price-lists/{id:guid}")]
    public async Task<IActionResult> GetPriceList(Guid id, CancellationToken ct)
    {
        var pl = await _sales.GetPriceList(id, ct);
        return pl is null ? NotFound() : Ok(pl);
    }

    [HttpPost("price-lists")]
    public async Task<IActionResult> CreatePriceList([FromBody] CreatePriceListRequest request, CancellationToken ct)
    {
        var id = await _sales.CreatePriceList(_tenant.TenantId, request, ct);
        return Ok(new { id });
    }

    [HttpPut("price-lists/{id:guid}")]
    public async Task<IActionResult> UpdatePriceList(Guid id, [FromBody] UpdatePriceListRequest request, CancellationToken ct)
    {
        await _sales.UpdatePriceList(id, request, ct);
        return NoContent();
    }

    [HttpDelete("price-lists/{id:guid}")]
    public async Task<IActionResult> DeletePriceList(Guid id, CancellationToken ct)
    {
        await _sales.DeletePriceList(id, ct);
        return NoContent();
    }

    [HttpPost("price-lists/{id:guid}/lines")]
    public async Task<IActionResult> UpsertPriceListLine(Guid id, [FromBody] UpsertPriceListLineRequest request, CancellationToken ct)
    {
        await _sales.UpsertPriceListLine(id, _tenant.TenantId, request, ct);
        return NoContent();
    }

    [HttpDelete("price-lists/{id:guid}/lines/{productId:guid}")]
    public async Task<IActionResult> RemovePriceListLine(Guid id, Guid productId, CancellationToken ct)
    {
        await _sales.RemovePriceListLine(id, productId, ct);
        return NoContent();
    }

    [HttpGet("price-lists/{id:guid}/price/{productId:guid}")]
    public async Task<IActionResult> GetProductPrice(Guid id, Guid productId, CancellationToken ct)
    {
        var price = await _sales.GetProductPrice(id, productId, ct);
        return price is null ? NotFound() : Ok(new { unitPrice = price });
    }

    // ── AR Aging ──────────────────────────────────────────────────────────────

    [HttpGet("ar-aging")]
    public async Task<IActionResult> GetArAging([FromQuery] DateTime? asOf, [FromQuery] DateTime? fromDate, CancellationToken ct)
        => Ok(await _sales.GetArAging(asOf, fromDate, ct));

    // ── Proforma Invoice PDF ──────────────────────────────────────────────────

    [HttpGet("orders/{id:guid}/proforma-pdf")]
    public async Task<IActionResult> GetProformaPdf(Guid id, CancellationToken ct)
    {
        var result = await _salesOrderPdf.Build(id, ct, isProforma: true);
        if (result is null) return NotFound();
        var (pdf, soNumber) = result.Value;
        return File(pdf, "application/pdf", $"Proforma-{soNumber}.pdf");
    }
}
