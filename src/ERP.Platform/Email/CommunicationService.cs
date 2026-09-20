using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Email;

public class CommunicationService : ICommunicationService
{
    private readonly PlatformDbContext _db;
    private readonly PersistingEmailSender _emailSender;

    public CommunicationService(PlatformDbContext db, PersistingEmailSender emailSender)
    {
        _db = db;
        _emailSender = emailSender;
    }

    public async Task<IReadOnlyList<CommunicationDto>> GetAll(Guid tenantId, CommunicationStatus? statusFilter, CancellationToken cancellationToken)
    {
        var query = _db.Communications.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (statusFilter is not null)
            query = query.Where(c => c.Status == statusFilter);

        return await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CommunicationDto(
                c.Id, c.ToEmail, c.Subject, c.Context, c.AttachmentNames, c.Status, c.ErrorMessage, c.RetryCount, c.CreatedAt, c.LastAttemptAt))
            .ToListAsync(cancellationToken);
    }

    public async Task Resend(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var communication = await _db.Communications.SingleOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new DomainException("Communication not found.");

        if (communication.AttachmentNames is not null)
            throw new DomainException("This message had attachments, which aren't stored for resend — it can't be automatically resent.");

        var error = await _emailSender.SendRaw(communication.ToEmail, communication.Subject, communication.Body, cancellationToken);
        communication.RecordResendAttempt(error is null, error);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
