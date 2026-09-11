using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public class GetJobPostingsQueryHandler : IRequestHandler<GetJobPostingsQuery, IReadOnlyList<JobPostingDto>>
{
    private readonly IJobPostingReadService _readService;

    public GetJobPostingsQueryHandler(IJobPostingReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<JobPostingDto>> Handle(GetJobPostingsQuery request, CancellationToken cancellationToken)
        => _readService.GetAll(cancellationToken);
}
