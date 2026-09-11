using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Candidates;

public class GetCandidatesQueryHandler : IRequestHandler<GetCandidatesQuery, IReadOnlyList<CandidateDto>>
{
    private readonly ICandidateReadService _readService;

    public GetCandidatesQueryHandler(ICandidateReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<CandidateDto>> Handle(GetCandidatesQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
