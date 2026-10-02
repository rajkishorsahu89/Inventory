namespace ERP.Modules.HR.Domain.Training;

public interface ITrainingRepository
{
    Task<Training?> GetById(Guid id, CancellationToken cancellationToken);
    Task<TrainingEnrollment?> GetEnrollmentById(Guid id, CancellationToken cancellationToken);
    Task<TrainingEnrollment?> GetEnrollment(Guid trainingId, Guid employeeId, CancellationToken cancellationToken);
    Task Add(Training training, CancellationToken cancellationToken);
    Task AddEnrollment(TrainingEnrollment enrollment, CancellationToken cancellationToken);
}
