using MediatR;

namespace ERP.Modules.HR.Application.Training.GetMyEnrollments;

public record GetMyTrainingEnrollmentsQuery(Guid EmployeeId) : IRequest<IReadOnlyList<EnrollmentDto>>;
