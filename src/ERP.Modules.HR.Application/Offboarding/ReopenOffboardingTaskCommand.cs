using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public record ReopenOffboardingTaskCommand(Guid EmployeeId, Guid TaskId) : IRequest;
