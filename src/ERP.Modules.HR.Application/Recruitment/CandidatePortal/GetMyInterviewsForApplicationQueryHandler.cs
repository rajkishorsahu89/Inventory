using ERP.Modules.HR.Application.Recruitment.Interviews;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public class GetMyInterviewsForApplicationQueryHandler : IRequestHandler<GetMyInterviewsForApplicationQuery, IReadOnlyList<CandidateInterviewDto>>
{
    private readonly IInterviewReadService _readService;

    public GetMyInterviewsForApplicationQueryHandler(IInterviewReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<CandidateInterviewDto>> Handle(GetMyInterviewsForApplicationQuery request, CancellationToken cancellationToken)
        => _readService.GetForApplicationCandidateView(request.ApplicationId, request.CandidateId, cancellationToken);
}
