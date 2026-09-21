namespace ERP.Platform.Documents;

public interface IOrganisationDocumentService
{
    Task<IReadOnlyList<OrganisationDocumentDto>> GetAll(Guid tenantId, CancellationToken cancellationToken);

    Task<Guid> Upload(
        Guid tenantId, string fileName, string contentType, long sizeBytes, string category, Stream content,
        Guid uploadedByUserId, CancellationToken cancellationToken);

    Task<OrganisationDocumentDownload?> Download(Guid tenantId, Guid documentId, CancellationToken cancellationToken);

    Task Delete(Guid tenantId, Guid documentId, CancellationToken cancellationToken);
}
