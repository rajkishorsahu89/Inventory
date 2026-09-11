using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public record CompleteOnboardingTaskCommand(Guid EmployeeId, Guid TaskId) : IRequest;
