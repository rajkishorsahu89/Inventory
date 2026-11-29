using ERP.BuildingBlocks.Domain;

namespace ERP.Modules.Purchasing.Application;

public class SupplierDocument : Entity
{
    public Guid SupplierId { get; private set; }
    public Guid? PoId { get; private set; }
    // "QualityCertificate" | "TestReport" | "PackingList" | "Other"
    public string DocumentType { get; private set; } = null!;
    public string FileName { get; private set; } = null!;
    public string StorageKey { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTime UploadedAt { get; private set; }

    private SupplierDocument() { }

    public static SupplierDocument Create(Guid tenantId, Guid supplierId, Guid? poId,
        string documentType, string fileName, string storageKey, string? description)
        => new()
        {
            Id = Guid.NewGuid(), TenantId = tenantId,
            SupplierId = supplierId, PoId = poId,
            DocumentType = documentType.Trim(), FileName = fileName.Trim(),
            StorageKey = storageKey, Description = description?.Trim(),
            UploadedAt = DateTime.UtcNow,
        };
}
