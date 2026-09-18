using MediatR;

namespace ERP.Modules.HR.Application.Recruitment.Applications;

public class GetApplicationSourceSummaryQueryHandler : IRequestHandler<GetApplicationSourceSummaryQuery, IReadOnlyList<ApplicationSourceSummaryDto>>
{
    private readonly IJobApplicationReadService _readService;

    public GetApplicationSourceSummaryQueryHandler(IJobApplicationReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<ApplicationSourceSummaryDto>> Handle(GetApplicationSourceSummaryQuery request, CancellationToken cancellationToken)
        => _readService.GetSourceSummary(cancellationToken);
}
