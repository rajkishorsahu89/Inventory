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

    // "Highest VersionNumber per RootDocumentId" doesn't translate to SQL as an
    // IQueryable GroupBy+Select(g => g.First()) (EF Core throws at query-compile
    // time, not just returns wrong results) — this table is org-wide documents,
    // not per-employee-record scale, so grouping the already-tenant-filtered rows
    // in memory is the same "fetch simple, compute in C#" shape the CSV builders
    // already use for their fan-outs, not a step down in correctness or a real
    // performance concern at this size.
    public async Task<IReadOnlyList<OrganisationDocumentDto>> GetAll(Guid tenantId, CancellationToken cancellationToken)
    {
        var all = await _db.OrganisationDocuments.AsNoTracking().Where(d => d.TenantId == tenantId).ToListAsync(cancellationToken);

        return all
            .GroupBy(d => d.RootDocumentId)
            .Select(g => g.OrderByDescending(d => d.VersionNumber).First())
            .OrderByDescending(d => d.UploadedAt)
            .Select(ToDto)
            .ToList();
    }

    public Task<IReadOnlyList<OrganisationDocumentDto>> GetVersions(Guid tenantId, Guid rootDocumentId, CancellationToken cancellationToken)
        => Project(
            _db.OrganisationDocuments.Where(d => d.TenantId == tenantId && d.RootDocumentId == rootDocumentId),
            cancellationToken);

    public async Task<Guid> Upload(
        Guid tenantId, string fileName, string contentType, long sizeBytes, string category, Stream content,
        Guid uploadedByUserId, Guid? previousVersionId, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(extension))
            throw new DomainException($"Only {string.Join(", ", AllowedExtensions)} files are allowed.");
        if (sizeBytes <= 0 || sizeBytes > OrganisationDocument.MaxSizeBytes)
            throw new DomainException("Files larger than 10 MB are not allowed.");

        OrganisationDocument? previousVersion = null;
        if (previousVersionId is not null)
        {
            previousVersion = await _db.OrganisationDocuments.SingleOrDefaultAsync(
                d => d.Id == previousVersionId && d.TenantId == tenantId, cancellationToken)
                ?? throw new DomainException("The document you're replacing was not found.");
        }

        var categoryValue = Enum.Parse<OrganisationDocumentCategory>(category, ignoreCase: true);
        var storageKey = await _storage.Save(tenantId, extension, content, cancellationToken);

        var document = OrganisationDocument.Upload(
            tenantId, fileName, contentType, sizeBytes, categoryValue, storageKey, uploadedByUserId, previousVersion);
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
        => (await query.AsNoTracking().OrderByDescending(d => d.UploadedAt).ToListAsync(cancellationToken))
            .Select(ToDto)
            .ToList();

    private static OrganisationDocumentDto ToDto(OrganisationDocument d)
        => new(d.Id, d.FileName, d.ContentType, d.SizeBytes, d.Category.ToString(), d.UploadedByUserId, d.UploadedAt,
            d.RootDocumentId, d.VersionNumber);
}
