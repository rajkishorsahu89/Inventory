using ERP.Modules.Projects.Application.Attachments;
using ERP.Modules.Projects.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Projects.Infrastructure.Persistence;

public class TaskAttachmentService : ITaskAttachmentService
{
    private readonly ProjectsDbContext _db;
    private readonly ITaskAttachmentStorage _storage;

    public TaskAttachmentService(ProjectsDbContext db, ITaskAttachmentStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<IReadOnlyList<TaskAttachmentDto>> GetByTask(Guid taskId, CancellationToken ct)
        => await _db.TaskAttachments
            .AsNoTracking()
            .Where(a => a.TaskId == taskId)
            .OrderByDescending(a => a.UploadedAt)
            .Select(a => new TaskAttachmentDto(a.Id, a.TaskId, a.ProjectId, a.FileName, a.ContentType, a.FileSizeBytes, a.UploadedBy, a.UploadedAt))
            .ToListAsync(ct);

    public async Task<Guid> Upload(Guid tenantId, Guid projectId, Guid taskId,
        string fileName, string contentType, long fileSizeBytes, string uploadedBy,
        Stream content, CancellationToken ct)
    {
        var storageKey = await _storage.Save(tenantId, taskId, fileName, contentType, content, ct);
        var attachment = TaskAttachment.Create(tenantId, taskId, projectId, fileName, storageKey, contentType, fileSizeBytes, uploadedBy);
        _db.TaskAttachments.Add(attachment);
        await _db.SaveChangesAsync(ct);
        return attachment.Id;
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> Download(Guid attachmentId, CancellationToken ct)
    {
        var attachment = await _db.TaskAttachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == attachmentId, ct)
            ?? throw new InvalidOperationException("Attachment not found.");
        var stream = await _storage.Open(attachment.StorageKey, ct);
        return (stream, attachment.FileName, attachment.ContentType);
    }

    public async Task Delete(Guid tenantId, Guid attachmentId, CancellationToken ct)
    {
        var attachment = await _db.TaskAttachments.SingleOrDefaultAsync(a => a.Id == attachmentId, ct)
            ?? throw new InvalidOperationException("Attachment not found.");
        await _storage.Delete(attachment.StorageKey, ct);
        _db.TaskAttachments.Remove(attachment);
        await _db.SaveChangesAsync(ct);
    }
}
