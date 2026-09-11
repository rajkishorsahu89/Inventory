namespace ERP.Modules.HR.Application.Recruitment.Candidates;

// Mirrors IEmployeeDocumentStorage's contract exactly (opaque server-generated
// storage key, never the caller-supplied file name) but kept as a separate
// interface/implementation rather than shared — candidates and employee
// documents are different retention/lifecycle concerns even though the local-disk
// mechanics happen to be identical today.
public interface IResumeStorage
{
    Task<string> Save(Guid tenantId, Guid candidateId, string fileExtension, Stream content, CancellationToken cancellationToken);

    Task<Stream> Open(string storageKey, CancellationToken cancellationToken);
}
