using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.JobPostings;

public class GetJobPostingQueryHandler : IRequestHandler<GetJobPostingQuery, JobPostingDto?>
{
    private readonly IJobPostingReadService _readService;

    public GetJobPostingQueryHandler(IJobPostingReadService readService)
    {
        _readService = readService;
    }

    public Task<JobPostingDto?> Handle(GetJobPostingQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
