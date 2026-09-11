using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public record GetOnboardingTasksQuery(Guid EmployeeId) : IRequest<IReadOnlyList<OnboardingTaskDto>>;
