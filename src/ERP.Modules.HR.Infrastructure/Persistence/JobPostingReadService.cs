using ERP.Modules.HR.Application.Recruitment.JobPostings;
using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class JobPostingReadService : IJobPostingReadService
{
    private readonly HrDbContext _db;

    public JobPostingReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<JobPostingDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.JobPostings.OrderByDescending(j => j.OpenedAt)).ToListAsync(cancellationToken);

    public async Task<JobPostingDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.JobPostings.Where(j => j.Id == id)).SingleOrDefaultAsync(cancellationToken);

    // Left joins throughout — a posting with no department/designation set, or
    // with zero applications yet, must still come back rather than disappear.
    private IQueryable<JobPostingDto> Project(IQueryable<JobPosting> source)
        => from j in source.AsNoTracking()
           join d in _db.Departments.AsNoTracking() on j.DepartmentId equals d.Id into departments
           from d in departments.DefaultIfEmpty()
           join ds in _db.Designations.AsNoTracking() on j.DesignationId equals ds.Id into designations
           from ds in designations.DefaultIfEmpty()
           select new JobPostingDto(
               j.Id,
               j.Title,
               j.DepartmentId, d != null ? d.Name : null,
               j.DesignationId, ds != null ? ds.Name : null,
               j.Description,
               j.EmploymentType.ToString(),
               j.PositionsCount,
               j.Status.ToString(),
               j.OpenedAt,
               j.ClosedAt,
               _db.JobApplications.Count(a => a.JobPostingId == j.Id));
}
