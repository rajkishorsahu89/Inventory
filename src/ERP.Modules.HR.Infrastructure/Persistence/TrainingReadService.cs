using ERP.BuildingBlocks.MultiTenancy;
using ERP.Modules.HR.Application.Training;
using ERP.Modules.HR.Domain.Training;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class TrainingReadService : ITrainingReadService
{
    private readonly HrDbContext _db;
    private readonly ITenantContext _tenantContext;

    public TrainingReadService(HrDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<TrainingDto>> GetAll(CancellationToken cancellationToken)
    {
        var trainings = await _db.Trainings
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        var trainingIds = trainings.Select(t => t.Id).ToList();
        var enrollments = await _db.TrainingEnrollments
            .Where(e => trainingIds.Contains(e.TrainingId))
            .Select(e => new { e.TrainingId, e.Status })
            .ToListAsync(cancellationToken);

        var countMap = enrollments.GroupBy(e => e.TrainingId).ToDictionary(
            g => g.Key,
            g => (Total: g.Count(), Completed: g.Count(e => e.Status == EnrollmentStatus.Completed)));

        return trainings.Select(t =>
        {
            var (total, completed) = countMap.TryGetValue(t.Id, out var c) ? c : (0, 0);
            return new TrainingDto(t.Id, t.Title, t.Description, t.Category, t.DurationHours, t.Status.ToString(), t.ScheduledDate, t.CreatedAt, total, completed);
        }).ToList();
    }

    public async Task<IReadOnlyList<EnrollmentDto>> GetEnrollmentsByTraining(Guid trainingId, CancellationToken cancellationToken)
    {
        var training = await _db.Trainings.SingleOrDefaultAsync(t => t.Id == trainingId, cancellationToken);
        if (training is null) return [];

        var enrollmentData = await _db.TrainingEnrollments
            .Where(e => e.TrainingId == trainingId)
            .OrderByDescending(e => e.EnrolledAt)
            .ToListAsync(cancellationToken);

        var employeeIds = enrollmentData.Select(e => e.EmployeeId).Distinct().ToList();
        var employees = await _db.Employees
            .Where(e => employeeIds.Contains(e.Id))
            .Select(e => new { e.Id, Name = e.FirstName + " " + e.LastName })
            .ToListAsync(cancellationToken);
        var employeeMap = employees.ToDictionary(e => e.Id, e => e.Name);

        return enrollmentData.Select(e => new EnrollmentDto(
            e.Id, e.TrainingId, training.Title, training.Category, training.DurationHours,
            e.EmployeeId, employeeMap.GetValueOrDefault(e.EmployeeId, "Unknown"),
            e.Status.ToString(), e.EnrolledAt, e.CompletedAt, e.Score, e.Notes)).ToList();
    }

    public async Task<IReadOnlyList<EnrollmentDto>> GetEnrollmentsByEmployee(Guid employeeId, CancellationToken cancellationToken)
    {
        var enrollmentData = await _db.TrainingEnrollments
            .Where(e => e.EmployeeId == employeeId)
            .OrderByDescending(e => e.EnrolledAt)
            .ToListAsync(cancellationToken);

        var trainingIds = enrollmentData.Select(e => e.TrainingId).Distinct().ToList();
        var trainings = await _db.Trainings
            .Where(t => trainingIds.Contains(t.Id))
            .ToListAsync(cancellationToken);
        var trainingMap = trainings.ToDictionary(t => t.Id);

        return enrollmentData.Select(e =>
        {
            trainingMap.TryGetValue(e.TrainingId, out var t);
            return new EnrollmentDto(
                e.Id, e.TrainingId,
                t?.Title ?? "Unknown", t?.Category, t?.DurationHours,
                e.EmployeeId, string.Empty,
                e.Status.ToString(), e.EnrolledAt, e.CompletedAt, e.Score, e.Notes);
        }).ToList();
    }
}
