using ERP.BuildingBlocks.Domain;
using ERP.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Platform.Documents;

public class OrganisationDocumentService : IOrganisationDocumentService
{
    // Allowlist, not a denylist — an unrecognised extension is rejected rather than
    // merely warned about, since this file ends up served back out via download.
    // Same list as UploadEmployeeDocumentCommandValidator.
    public static readonly IReadOnlySet<string> AllowedExtensions =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx" };

    private readonly PlatformDbContext _db;
    private readonly IOrganisationDocumentStorage _storage;

    public OrganisationDocumentService(PlatformDbContext db, IOrganisationDocumentStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public Task<IReadOnlyList<OrganisationDocumentDto>> GetAll(Guid tenantId, CancellationToken cancellationToken)
        => Project(_db.OrganisationDocuments.Where(d => d.TenantId == tenantId), cancellationToken);

    public async Task<Guid> Upload(
        Guid tenantId, string fileName, string contentType, long sizeBytes, string category, Stream content,
        Guid uploadedByUserId, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(extension))
            throw new DomainException($"Only {string.Join(", ", AllowedExtensions)} files are allowed.");
        if (sizeBytes <= 0 || sizeBytes > OrganisationDocument.MaxSizeBytes)
            throw new DomainException("Files larger than 10 MB are not allowed.");

        var categoryValue = Enum.Parse<OrganisationDocumentCategory>(category, ignoreCase: true);
        var storageKey = await _storage.Save(tenantId, extension, content, cancellationToken);

        var document = OrganisationDocument.Upload(tenantId, fileName, contentType, sizeBytes, categoryValue, storageKey, uploadedByUserId);
        _db.OrganisationDocuments.Add(document);
        await _db.SaveChangesAsync(cancellationToken);

        return document.Id;
    }

    public async Task<OrganisationDocumentDownload?> Download(Guid tenantId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _db.OrganisationDocuments
            .AsNoTracking()
            .SingleOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken);
        if (document is null) return null;

        var content = await _storage.Open(document.StorageKey, cancellationToken);
        return new OrganisationDocumentDownload(content, document.FileName, document.ContentType);
    }

    public async Task Delete(Guid tenantId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await _db.OrganisationDocuments.SingleOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken);
        if (document is null) return;

        await _storage.Delete(document.StorageKey, cancellationToken);
        _db.OrganisationDocuments.Remove(document);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<OrganisationDocumentDto>> Project(IQueryable<OrganisationDocument> query, CancellationToken cancellationToken)
        => await query
            .AsNoTracking()
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new OrganisationDocumentDto(d.Id, d.FileName, d.ContentType, d.SizeBytes, d.Category.ToString(), d.UploadedByUserId, d.UploadedAt))
            .ToListAsync(cancellationToken);
}
