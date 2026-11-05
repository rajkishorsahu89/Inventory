using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class GetApplicationsForCandidateQueryHandler : IRequestHandler<GetApplicationsForCandidateQuery, IReadOnlyList<JobApplicationDto>>
{
    private readonly IJobApplicationReadService _readService;

    public GetApplicationsForCandidateQueryHandler(IJobApplicationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<JobApplicationDto>> Handle(GetApplicationsForCandidateQuery request, CancellationToken cancellationToken)
        => _readService.GetForCandidate(request.CandidateId, cancellationToken);
}
