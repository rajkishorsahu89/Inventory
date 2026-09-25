using ERP.Modules.HR.Application.EmployeeCases;
using ERP.Modules.HR.Domain.EmployeeCases;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeCaseReadService : IEmployeeCaseReadService
{
    private readonly HrDbContext _db;

    public EmployeeCaseReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<EmployeeCaseDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.EmployeeCases.Where(c => c.Id == id)).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeCaseDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.EmployeeCases.OrderByDescending(c => c.CreatedAt)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeCaseDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.EmployeeCases.Where(c => c.EmployeeId == employeeId).OrderByDescending(c => c.CreatedAt)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeCaseDto>> GetGrievancesRaisedBy(Guid employeeId, Guid raisedByUserId, CancellationToken cancellationToken)
        => await Project(_db.EmployeeCases
                .Where(c => c.EmployeeId == employeeId && c.RaisedByUserId == raisedByUserId && c.Type == EmployeeCaseType.Grievance)
                .OrderByDescending(c => c.CreatedAt))
            .ToListAsync(cancellationToken);

    // Ordering is applied to the raw entity queryable before this Select projects
    // into the DTO — EF can't translate an OrderBy applied after a projection.
    private static IQueryable<EmployeeCaseDto> Project(IQueryable<EmployeeCase> query)
        => query.AsNoTracking().Select(c => new EmployeeCaseDto(
            c.Id, c.EmployeeId, c.Type.ToString(), c.Description, c.RelatedParty, c.RaisedByUserId,
            c.Status.ToString(), c.ResolutionNotes, c.ResolvedByUserId, c.ResolvedAt, c.CreatedAt));
}
