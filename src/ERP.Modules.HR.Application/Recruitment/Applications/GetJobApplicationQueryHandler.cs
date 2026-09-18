using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class GetJobApplicationQueryHandler : IRequestHandler<GetJobApplicationQuery, JobApplicationDto?>
{
    private readonly IJobApplicationReadService _readService;

    public GetJobApplicationQueryHandler(IJobApplicationReadService readService)
    {
        _readService = readService;
    }

    public Task<JobApplicationDto?> Handle(GetJobApplicationQuery request, CancellationToken cancellationToken)
        => _readService.GetById(request.Id, cancellationToken);
}
