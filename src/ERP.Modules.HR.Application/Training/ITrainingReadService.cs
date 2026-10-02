namespace ERP.Modules.HR.Application.Training;

public interface ITrainingReadService
{
    Task<IReadOnlyList<TrainingDto>> GetAll(CancellationToken cancellationToken);
    Task<IReadOnlyList<EnrollmentDto>> GetEnrollmentsByTraining(Guid trainingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EnrollmentDto>> GetEnrollmentsByEmployee(Guid employeeId, CancellationToken cancellationToken);
}
