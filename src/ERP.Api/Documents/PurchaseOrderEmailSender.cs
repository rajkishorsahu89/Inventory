using ERP.Modules.Purchasing.Application;
using ERP.Platform.Email;

namespace ERP.Api.Documents;

public class PurchaseOrderEmailSender
{
    private readonly PurchaseOrderPdfBuilder _builder;
    private readonly IPurchasingService _purchasing;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplates;
    private readonly ILogger<PurchaseOrderEmailSender> _logger;

    public PurchaseOrderEmailSender(
        PurchaseOrderPdfBuilder builder,
        IPurchasingService purchasing,
        IEmailSender emailSender,
        IEmailTemplateService emailTemplates,
        ILogger<PurchaseOrderEmailSender> logger)
    {
        _builder = builder;
        _purchasing = purchasing;
        _emailSender = emailSender;
        _emailTemplates = emailTemplates;
        _logger = logger;
    }

    public async Task Send(Guid orderId, Guid tenantId, CancellationToken ct)
    {
        var result = await _builder.Build(orderId, ct);
        if (result is null)
            throw new InvalidOperationException("Purchase order not found.");

        var (pdf, poNumber) = result.Value;

        var order = await _purchasing.GetOrder(orderId, ct)
            ?? throw new InvalidOperationException("Purchase order not found.");

        var suppliers = await _purchasing.GetSuppliers(ct);
        var supplier = suppliers.FirstOrDefault(s => s.Id == order.SupplierId);
        var email = supplier?.Email;

        if (string.IsNullOrWhiteSpace(email))
            throw new InvalidOperationException("No email address on record for this supplier.");

        var (subject, body) = await _emailTemplates.Render(
            tenantId,
            EmailTemplateCatalog.PurchaseOrderSent,
            new Dictionary<string, string>
            {
                ["VendorName"]  = order.SupplierName,
                ["PoNumber"]    = poNumber,
                ["OrderDate"]   = order.OrderDate.ToString("dd MMM yyyy"),
                ["CompanyName"] = "AdvancedERP",
            },
            ct);

        await _emailSender.SendAsync(
            email,
            subject,
            body,
            ct,
            new[] { new EmailAttachment($"{poNumber}.pdf", "application/pdf", pdf) },
            context: "purchasing.po_emailed");

        _logger.LogInformation("PO {PoNumber} emailed to {Email}.", poNumber, email);
    }
}
