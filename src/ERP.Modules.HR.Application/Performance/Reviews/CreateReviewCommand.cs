using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public record CreateReviewCommand(Guid EmployeeId, DateOnly PeriodStart, DateOnly PeriodEnd) : IRequest<Guid>;
