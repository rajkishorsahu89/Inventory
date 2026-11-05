using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public class DownloadCandidateDocumentQueryHandler : IRequestHandler<DownloadCandidateDocumentQuery, CandidateDocumentDownload?>
{
    private readonly ICandidateDocumentRequestRepository _repository;
    private readonly ICandidateDocumentStorage _storage;

    public DownloadCandidateDocumentQueryHandler(ICandidateDocumentRequestRepository repository, ICandidateDocumentStorage storage)
    {
        _repository = repository;
        _storage = storage;
    }

    public async Task<CandidateDocumentDownload?> Handle(DownloadCandidateDocumentQuery request, CancellationToken cancellationToken)
    {
        var docRequest = await _repository.GetById(request.RequestId, cancellationToken);
        if (docRequest?.StorageKey is null || docRequest.OriginalFileName is null)
            return null;

        var stream = await _storage.Open(docRequest.StorageKey, cancellationToken);
        return new CandidateDocumentDownload(stream, docRequest.OriginalFileName);
    }
}
