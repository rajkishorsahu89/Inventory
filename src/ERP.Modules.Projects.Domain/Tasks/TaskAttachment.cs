using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Projects.Domain.Tasks;

public class TaskAttachment : Entity
{
    public Guid TaskId { get; private set; }
    public Guid ProjectId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string StorageKey { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long FileSizeBytes { get; private set; }
    public string UploadedBy { get; private set; } = null!;
    public DateTime UploadedAt { get; private set; }

    private TaskAttachment() { }

    public static TaskAttachment Create(Guid tenantId, Guid taskId, Guid projectId,
        string fileName, string storageKey, string contentType, long fileSizeBytes, string uploadedBy)
        => new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TaskId = taskId,
            ProjectId = projectId,
            FileName = fileName,
            StorageKey = storageKey,
            ContentType = contentType,
            FileSizeBytes = fileSizeBytes,
            UploadedBy = uploadedBy,
            UploadedAt = DateTime.UtcNow,
        };
}
