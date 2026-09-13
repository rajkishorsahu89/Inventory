using ERP.BuildingBlocks.Identity;
using ERP.Modules.HR.Application.Recruitment.Applications;
using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.CandidatePortal;

public class GetMyApplicationsQueryHandler : IRequestHandler<GetMyApplicationsQuery, IReadOnlyList<MyApplicationDto>>
{
    private readonly IJobApplicationReadService _readService;
    private readonly ICurrentCandidateContext _currentCandidate;

    public GetMyApplicationsQueryHandler(IJobApplicationReadService readService, ICurrentCandidateContext currentCandidate)
    {
        _readService = readService;
        _currentCandidate = currentCandidate;
    }

    public async Task<IReadOnlyList<MyApplicationDto>> Handle(GetMyApplicationsQuery request, CancellationToken cancellationToken)
    {
        var applications = await _readService.GetForCandidate(_currentCandidate.CandidateId, cancellationToken);
        return applications.Select(a => new MyApplicationDto(a.Id, a.JobPostingTitle, a.Stage, a.AppliedAt)).ToList();
    }
}
