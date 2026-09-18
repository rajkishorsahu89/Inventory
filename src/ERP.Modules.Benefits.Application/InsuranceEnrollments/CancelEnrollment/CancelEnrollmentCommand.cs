using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.CancelEnrollment;

public record CancelEnrollmentCommand(Guid EnrollmentId) : IRequest;
