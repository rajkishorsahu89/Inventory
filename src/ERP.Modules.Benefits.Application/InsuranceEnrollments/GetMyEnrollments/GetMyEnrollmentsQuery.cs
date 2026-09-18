using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.GetMyEnrollments;

public record GetMyEnrollmentsQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EnrollmentDto>>;
