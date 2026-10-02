using MediatR;

namespace ERP.Modules.HR.Application.Performance.Reviews;

public record SubmitSelfAssessmentCommand(Guid ReviewId, Guid EmployeeId, int SelfRating, string? SelfComments) : IRequest;
