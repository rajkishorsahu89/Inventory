namespace ERP.Modules.Projects.Application.Attachments;

public record TaskAttachmentDto(
    Guid Id,
    Guid TaskId,
    Guid ProjectId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string UploadedBy,
    DateTime UploadedAt);

public interface ITaskAttachmentStorage
{
    Task<string> Save(Guid tenantId, Guid taskId, string fileName, string contentType, Stream content, CancellationToken ct);
    Task<Stream> Open(string storageKey, CancellationToken ct);
    Task Delete(string storageKey, CancellationToken ct);
}

public interface ITaskAttachmentService
{
    Task<IReadOnlyList<TaskAttachmentDto>> GetByTask(Guid taskId, CancellationToken ct);
    Task<Guid> Upload(Guid tenantId, Guid projectId, Guid taskId, string fileName, string contentType, long fileSizeBytes, string uploadedBy, Stream content, CancellationToken ct);
    Task<(Stream Stream, string FileName, string ContentType)> Download(Guid attachmentId, CancellationToken ct);
    Task Delete(Guid tenantId, Guid attachmentId, CancellationToken ct);
}
