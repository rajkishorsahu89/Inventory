using MediatR;

namespace ERP.Modules.HR.Application.Training.GetEnrollments;

public record GetEnrollmentsByTrainingQuery(Guid TrainingId) : IRequest<IReadOnlyList<EnrollmentDto>>;
