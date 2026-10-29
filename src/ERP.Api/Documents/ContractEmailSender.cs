using ERP.Platform.Email;

namespace ERP.Api.Documents;

public class ContractEmailSender
{
    private readonly ContractPdfBuilder _builder;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<ContractEmailSender> _logger;

    public ContractEmailSender(ContractPdfBuilder builder, IEmailSender emailSender, ILogger<ContractEmailSender> logger)
    {
        _builder = builder;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task Send(Guid contractId, string recipientEmail, CancellationToken ct)
    {
        var result = await _builder.Build(contractId, ct);
        if (result is null)
            throw new InvalidOperationException("Contract not found.");

        var (pdf, contractNumber) = result.Value;

        var subject = $"Contract {contractNumber}";
        var body = $"<p>Please find attached contract <strong>{contractNumber}</strong> for your review and signature.</p>"
                 + "<p>If you have any questions, please reply to this email.</p>";

        await _emailSender.SendAsync(
            recipientEmail,
            subject,
            body,
            ct,
            new[] { new EmailAttachment($"{contractNumber}.pdf", "application/pdf", pdf) },
            context: "contracts.contract_emailed");

        _logger.LogInformation("Contract {ContractNumber} emailed to {Email}.", contractNumber, recipientEmail);
    }

    public async Task SendSigningLink(
        string contractNumber, string contractTitle, string partyName,
        string token, string recipientEmail, string frontendBaseUrl, CancellationToken ct)
    {
        var signingUrl = $"{frontendBaseUrl}/sign/{token}";
        var subject = $"Action Required: Please sign contract {contractNumber}";
        var body = $@"<div style='font-family:sans-serif;max-width:600px;color:#1f2937'>
            <h2 style='margin-top:0'>Contract Signature Request</h2>
            <p>You have been requested to review and sign the following contract:</p>
            <table style='border-collapse:collapse;width:100%;margin-bottom:16px'>
                <tr><td style='padding:8px 12px;background:#f3f4f6;color:#6b7280;width:120px'>Contract #</td><td style='padding:8px 12px;background:#f9fafb'><strong>{contractNumber}</strong></td></tr>
                <tr><td style='padding:8px 12px;background:#f3f4f6;color:#6b7280'>Subject</td><td style='padding:8px 12px;background:#f9fafb'>{contractTitle}</td></tr>
                <tr><td style='padding:8px 12px;background:#f3f4f6;color:#6b7280'>Party</td><td style='padding:8px 12px;background:#f9fafb'>{partyName}</td></tr>
            </table>
            <p>Click the button below to review and sign the contract. The link expires in 30 days.</p>
            <p><a href='{signingUrl}' style='display:inline-block;background:#4f46e5;color:#fff;padding:12px 28px;border-radius:8px;text-decoration:none;font-weight:600'>Review &amp; Sign Contract</a></p>
            <p style='color:#9ca3af;font-size:13px'>If the button doesn't work, copy and paste this link into your browser:<br/><a href='{signingUrl}' style='color:#4f46e5'>{signingUrl}</a></p>
        </div>";

        await _emailSender.SendAsync(recipientEmail, subject, body, ct, null,
            context: "contracts.signing_link_sent");
        _logger.LogInformation("Signing link for {ContractNumber} sent to {Email}.", contractNumber, recipientEmail);
    }
}
