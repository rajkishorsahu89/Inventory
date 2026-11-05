using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.HR.Domain.Recruitment;

public class CandidateDocumentRequest : Entity
{
    public Guid CandidateId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public string? StorageKey { get; private set; }
    public string? OriginalFileName { get; private set; }
    public DateTimeOffset? UploadedAt { get; private set; }

    private CandidateDocumentRequest() { }

    public static CandidateDocumentRequest Create(Guid tenantId, Guid candidateId, string title, string? description)
        => new() { Id = Guid.NewGuid(), TenantId = tenantId, CandidateId = candidateId, Title = title, Description = description, RequestedAt = DateTimeOffset.UtcNow };

    public void MarkUploaded(string storageKey, string originalFileName)
    {
        StorageKey = storageKey;
        OriginalFileName = originalFileName;
        UploadedAt = DateTimeOffset.UtcNow;
    }

    public void ClearUpload()
    {
        StorageKey = null;
        OriginalFileName = null;
        UploadedAt = null;
    }
}
