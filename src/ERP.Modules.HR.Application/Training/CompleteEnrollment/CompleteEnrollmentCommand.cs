using MediatR;

namespace ERP.Modules.HR.Application.Training.CompleteEnrollment;

public record CompleteEnrollmentCommand(Guid EnrollmentId, int? Score, string? Notes) : IRequest;
