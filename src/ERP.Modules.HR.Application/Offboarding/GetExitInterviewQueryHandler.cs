using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public class GetExitInterviewQueryHandler : IRequestHandler<GetExitInterviewQuery, ExitInterviewDto?>
{
    private readonly IExitInterviewReadService _readService;

    public GetExitInterviewQueryHandler(IExitInterviewReadService readService)
    {
        _readService = readService;
    }

    public Task<ExitInterviewDto?> Handle(GetExitInterviewQuery request, CancellationToken cancellationToken)
        => _readService.GetByEmployeeId(request.EmployeeId, cancellationToken);
}
