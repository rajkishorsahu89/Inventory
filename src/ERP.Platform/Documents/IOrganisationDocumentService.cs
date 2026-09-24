namespace ERP.Platform.Documents;

public interface IOrganisationDocumentService
{
    // Current version only — one row per RootDocumentId, whichever has the
    // highest VersionNumber. See GetVersions for a specific document's full history.
    Task<IReadOnlyList<OrganisationDocumentDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrganisationDocumentDto>> GetVersions(Guid tenantId, Guid rootDocumentId, CancellationToken cancellationToken);

    // previousVersionId: when set, this upload becomes the next version of that
    // existing document (same RootDocumentId, VersionNumber + 1) instead of a
    // brand-new, unrelated document.
    Task<Guid> Upload(
        Guid tenantId, string fileName, string contentType, long sizeBytes, string category, Stream content,
        Guid uploadedByUserId, Guid? previousVersionId, CancellationToken cancellationToken);

    Task<OrganisationDocumentDownload?> Download(Guid tenantId, Guid documentId, CancellationToken cancellationToken);

    Task Delete(Guid tenantId, Guid documentId, CancellationToken cancellationToken);
}
