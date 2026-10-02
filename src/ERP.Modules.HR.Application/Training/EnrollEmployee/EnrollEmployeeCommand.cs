using MediatR;

namespace ERP.Modules.HR.Application.Training.EnrollEmployee;

public record EnrollEmployeeCommand(Guid TrainingId, Guid EmployeeId) : IRequest<Guid>;
