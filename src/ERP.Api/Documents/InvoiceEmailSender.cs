using ERP.Platform.Email;

namespace ERP.Api.Documents;

public class InvoiceEmailSender
{
    private readonly InvoicePdfBuilder _builder;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<InvoiceEmailSender> _logger;

    public InvoiceEmailSender(InvoicePdfBuilder builder, IEmailSender emailSender, ILogger<InvoiceEmailSender> logger)
    {
        _builder = builder;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task Send(Guid invoiceId, CancellationToken ct)
    {
        var result = await _builder.Build(invoiceId, ct);
        if (result is null)
            throw new InvalidOperationException("Invoice not found.");

        var (pdf, invoiceNumber, customerEmail) = result.Value;

        if (string.IsNullOrWhiteSpace(customerEmail))
            throw new InvalidOperationException("No email address on record for this customer.");

        var subject = $"Invoice {invoiceNumber} from your supplier";
        var body = $"<p>Please find attached invoice <strong>{invoiceNumber}</strong>.</p>"
                 + "<p>If you have any questions, please reply to this email.</p>";

        await _emailSender.SendAsync(
            customerEmail,
            subject,
            body,
            ct,
            new[] { new EmailAttachment($"{invoiceNumber}.pdf", "application/pdf", pdf) },
            context: "sales.invoice_emailed");

        _logger.LogInformation("Invoice {InvoiceNumber} emailed to {Email}.", invoiceNumber, customerEmail);
    }
}
