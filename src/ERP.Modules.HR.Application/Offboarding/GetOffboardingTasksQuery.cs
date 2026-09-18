using MediatR;

namespace ERP.Modules.HR.Application.Offboarding;

public record GetOffboardingTasksQuery(Guid EmployeeId) : IRequest<IReadOnlyList<OffboardingTaskDto>>;
