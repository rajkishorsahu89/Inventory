using MediatR;

namespace ERP.Modules.Benefits.Application.InsuranceEnrollments.GetAllEnrollments;

public record GetAllEnrollmentsQuery : IRequest<IReadOnlyList<EnrollmentDto>>;
