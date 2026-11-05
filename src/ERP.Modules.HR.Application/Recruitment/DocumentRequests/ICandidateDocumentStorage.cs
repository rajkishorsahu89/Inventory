namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public interface ICandidateDocumentStorage
{
    Task<string> Save(Guid tenantId, Guid candidateId, string fileExtension, Stream content, CancellationToken cancellationToken);
    Task<Stream> Open(string storageKey, CancellationToken cancellationToken);
}
