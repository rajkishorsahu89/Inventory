namespace ERP.Modules.HR.Domain.Recruitment;

public interface ICandidateDocumentRequestRepository
{
    Task<CandidateDocumentRequest?> GetById(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<CandidateDocumentRequest>> GetForCandidate(Guid candidateId, CancellationToken cancellationToken);
    Task Add(CandidateDocumentRequest request, CancellationToken cancellationToken);
}
