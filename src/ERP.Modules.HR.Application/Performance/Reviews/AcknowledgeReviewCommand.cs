using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public record AcknowledgeReviewCommand(Guid ReviewId, string? EmployeeComments) : IRequest;
