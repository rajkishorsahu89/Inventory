using ERP.BuildingBlocks.MultiTenancy;
using ERP.Platform.Persistence;

namespace ERP.Platform.Email;

// Wraps whichever real transport is registered (AzureEmailSender or
// LoggingEmailSender — see DependencyInjection) so every IEmailSender caller
// is captured in the Communications log automatically, without each of the
// dozen-plus call sites needing to remember to log anything itself. This is
// also where a transport failure gets caught and swallowed now (moved out of
// AzureEmailSender itself) — "email delivery failing should never take down
// the request that triggered it" still holds, it's just recorded as Failed
// here instead of only reaching a log line nobody was looking at.
public class PersistingEmailSender : IEmailSender
{
    private readonly IEmailSender _inner;
    private readonly PlatformDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PersistingEmailSender(IEmailSender inner, PlatformDbContext db, ITenantContext tenantContext)
    {
        _inner = inner;
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task SendAsync(
        string toEmail, string subject, string htmlBody, CancellationToken cancellationToken,
        IReadOnlyList<EmailAttachment>? attachments = null, string? context = null)
    {
        var tenantId = TryResolveTenantId();
        var attachmentNames = attachments is { Count: > 0 }
            ? string.Join(", ", attachments.Select(a => a.FileName))
            : null;

        Communication record;
        try
        {
            await _inner.SendAsync(toEmail, subject, htmlBody, cancellationToken, attachments, context);
            record = Communication.Sent(tenantId, toEmail, subject, htmlBody, context, attachmentNames);
        }
        catch (Exception ex)
        {
            record = Communication.Failed(tenantId, toEmail, subject, htmlBody, context, attachmentNames, ex.Message);
        }

        _db.Communications.Add(record);
        await _db.SaveChangesAsync(cancellationToken);
    }

    // Used by CommunicationService.Resend to retry the transport for an
    // existing row without creating a second Communication record for the
    // same logical message.
    internal async Task<string?> SendRaw(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        try
        {
            await _inner.SendAsync(toEmail, subject, htmlBody, cancellationToken);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private Guid? TryResolveTenantId()
    {
        try
        {
            return _tenantContext.TenantId;
        }
        catch
        {
            // No JWT tenant claim on this request (self-service password-reset
            // request, signup's own welcome email, platform-staff endpoints) —
            // still record the send, just not attributable to a tenant.
            return null;
        }
    }
}
