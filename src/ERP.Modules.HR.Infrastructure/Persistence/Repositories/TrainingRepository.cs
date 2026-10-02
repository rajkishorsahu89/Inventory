using ERP.Modules.HR.Domain.Training;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class TrainingRepository : ITrainingRepository
{
    private readonly HrDbContext _db;

    public TrainingRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Training?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Trainings.SingleOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<TrainingEnrollment?> GetEnrollmentById(Guid id, CancellationToken cancellationToken)
        => _db.TrainingEnrollments.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<TrainingEnrollment?> GetEnrollment(Guid trainingId, Guid employeeId, CancellationToken cancellationToken)
        => _db.TrainingEnrollments.SingleOrDefaultAsync(e => e.TrainingId == trainingId && e.EmployeeId == employeeId, cancellationToken);

    public Task Add(Training training, CancellationToken cancellationToken)
    {
        _db.Trainings.Add(training);
        return Task.CompletedTask;
    }

    public Task AddEnrollment(TrainingEnrollment enrollment, CancellationToken cancellationToken)
    {
        _db.TrainingEnrollments.Add(enrollment);
        return Task.CompletedTask;
    }
}
