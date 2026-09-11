using MediatR;

namespace ERP.Modules.HR.Application.Onboarding;

public record CreateOnboardingTaskCommand(Guid EmployeeId, string Title, string Category, DateOnly? DueDate) : IRequest<Guid>;
