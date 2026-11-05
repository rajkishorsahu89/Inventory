using ERP.Modules.HR.Domain.Recruitment;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.DocumentRequests;

public class GetMyDocumentRequestsQueryHandler : IRequestHandler<GetMyDocumentRequestsQuery, IReadOnlyList<CandidateDocumentRequestDto>>
{
    private readonly ICandidateDocumentRequestRepository _repository;

    public GetMyDocumentRequestsQueryHandler(ICandidateDocumentRequestRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<CandidateDocumentRequestDto>> Handle(GetMyDocumentRequestsQuery request, CancellationToken cancellationToken)
    {
        var requests = await _repository.GetForCandidate(request.CandidateId, cancellationToken);
        return requests.Select(r => new CandidateDocumentRequestDto(r.Id, r.CandidateId, r.Title, r.Description, r.RequestedAt, r.OriginalFileName, r.UploadedAt)).ToList();
    }
}
