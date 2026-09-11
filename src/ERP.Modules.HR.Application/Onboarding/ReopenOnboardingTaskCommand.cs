using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public record ReopenOnboardingTaskCommand(Guid EmployeeId, Guid TaskId) : IRequest;
