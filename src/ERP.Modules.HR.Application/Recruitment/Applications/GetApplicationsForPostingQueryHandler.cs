using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class GetApplicationsForPostingQueryHandler : IRequestHandler<GetApplicationsForPostingQuery, IReadOnlyList<JobApplicationDto>>
{
    private readonly IJobApplicationReadService _readService;

    public GetApplicationsForPostingQueryHandler(IJobApplicationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<JobApplicationDto>> Handle(GetApplicationsForPostingQuery request, CancellationToken cancellationToken)
        => _readService.GetForJobPosting(request.JobPostingId, cancellationToken);
}
