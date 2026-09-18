using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public record CompleteOffboardingTaskCommand(Guid EmployeeId, Guid TaskId) : IRequest;
