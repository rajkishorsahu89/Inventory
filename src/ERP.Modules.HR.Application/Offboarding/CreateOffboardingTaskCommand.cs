using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public record CreateOffboardingTaskCommand(Guid EmployeeId, string Title, string Category, DateOnly? DueDate) : IRequest<Guid>;
