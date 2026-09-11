using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public record DeleteOnboardingTaskCommand(Guid EmployeeId, Guid TaskId) : IRequest;
