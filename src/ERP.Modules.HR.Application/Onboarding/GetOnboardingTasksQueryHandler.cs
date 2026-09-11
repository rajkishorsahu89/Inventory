using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public class GetOnboardingTasksQueryHandler : IRequestHandler<GetOnboardingTasksQuery, IReadOnlyList<OnboardingTaskDto>>
{
    private readonly IOnboardingTaskReadService _readService;

    public GetOnboardingTasksQueryHandler(IOnboardingTaskReadService readService)
    {
        _readService = readService;
    }

    public Task<IReadOnlyList<OnboardingTaskDto>> Handle(GetOnboardingTasksQuery request, CancellationToken cancellationToken)
        => _readService.GetForEmployee(request.EmployeeId, cancellationToken);
}
