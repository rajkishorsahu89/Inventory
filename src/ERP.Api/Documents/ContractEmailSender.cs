using ERP.Platform.Email;

namespace ERP.Api.Documents;

public class ContractEmailSender
{
    private readonly ContractPdfBuilder _builder;
    private readonly IEmailSender _emailSender;
    private readonly IEmailTemplateService _emailTemplates;
    private readonly ILogger<ContractEmailSender> _logger;

    public ContractEmailSender(
        ContractPdfBuilder builder,
        IEmailSender emailSender,
        IEmailTemplateService emailTemplates,
        ILogger<ContractEmailSender> logger)
    {
        _builder = builder;
        _emailSender = emailSender;
        _emailTemplates = emailTemplates;
        _logger = logger;
    }

    public async Task Send(Guid tenantId, Guid contractId, string recipientEmail, CancellationToken ct)
    {
        var result = await _builder.Build(contractId, ct);
        if (result is null)
            throw new InvalidOperationException("Contract not found.");

        var (pdf, contractNumber) = result.Value;

        var (subject, body) = await _emailTemplates.Render(
            tenantId,
            EmailTemplateCatalog.ContractSent,
            new Dictionary<string, string>
            {
                ["ContractNumber"] = contractNumber,
            },
            ct);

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
        Guid tenantId,
        string contractNumber, string contractTitle, string partyName,
        string token, string recipientEmail, string frontendBaseUrl, CancellationToken ct)
    {
        var signingUrl = $"{frontendBaseUrl}/sign/{token}";

        var (subject, body) = await _emailTemplates.Render(
            tenantId,
            EmailTemplateCatalog.ContractSigningLink,
            new Dictionary<string, string>
            {
                ["ContractNumber"] = contractNumber,
                ["ContractTitle"]  = contractTitle,
                ["PartyName"]      = partyName,
                ["SigningUrl"]     = signingUrl,
            },
            ct);

        await _emailSender.SendAsync(recipientEmail, subject, body, ct, null,
            context: "contracts.signing_link_sent");
        _logger.LogInformation("Signing link for {ContractNumber} sent to {Email}.", contractNumber, recipientEmail);
    }
}
