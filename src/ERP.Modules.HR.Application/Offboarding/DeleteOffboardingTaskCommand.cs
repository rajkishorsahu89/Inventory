using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public record DeleteOffboardingTaskCommand(Guid EmployeeId, Guid TaskId) : IRequest;
