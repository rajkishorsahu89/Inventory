using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Crm.Domain.Marketing;

public enum ImportBatchStatus { Pending, Processing, Completed, Failed }

public class MarketingContactImportBatch : Entity
{
    public string FileName { get; private set; } = null!;
    public int TotalRows { get; private set; }
    public int ImportedCount { get; private set; }
    public int FailedCount { get; private set; }
    public ImportBatchStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid? TargetSegmentId { get; private set; }

    private MarketingContactImportBatch() { }

    public static MarketingContactImportBatch Create(Guid tenantId, string fileName, int totalRows, Guid? targetSegmentId)
    {
        return new MarketingContactImportBatch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FileName = fileName,
            TotalRows = totalRows,
            Status = ImportBatchStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            TargetSegmentId = targetSegmentId,
        };
    }

    public void Complete(int imported, int failed)
    {
        ImportedCount = imported;
        FailedCount = failed;
        Status = ImportBatchStatus.Completed;
    }

    public void Fail() => Status = ImportBatchStatus.Failed;
}
