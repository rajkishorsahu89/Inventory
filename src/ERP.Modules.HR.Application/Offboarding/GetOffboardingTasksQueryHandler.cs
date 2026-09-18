using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public class GetOffboardingTasksQueryHandler : IRequestHandler<GetOffboardingTasksQuery, IReadOnlyList<OffboardingTaskDto>>
{
    private readonly IOffboardingTaskReadService _readService;

    public GetOffboardingTasksQueryHandler(IOffboardingTaskReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<OffboardingTaskDto>> Handle(GetOffboardingTasksQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
