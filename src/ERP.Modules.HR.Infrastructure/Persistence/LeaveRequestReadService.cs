using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class LeaveRequestReadService : ILeaveRequestReadService
{
    private readonly HrDbContext _db;

    public LeaveRequestReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<LeaveRequestDto?> GetById(Guid id, CancellationToken cancellationToken)
        => await Project(_db.LeaveRequests.Where(l => l.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequestDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.LeaveRequests
                .Where(l => l.EmployeeId == employeeId)
                .OrderByDescending(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequestDto>> GetPending(CancellationToken cancellationToken)
        => await Project(_db.LeaveRequests
                .Where(l => l.Status == LeaveStatus.Pending)
                .OrderBy(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequestDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.LeaveRequests.OrderByDescending(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequestDto>> GetPendingForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken)
        => await Project(_db.LeaveRequests
                .Where(l => l.Status == LeaveStatus.Pending && employeeIds.Contains(l.EmployeeId))
                .OrderBy(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequestDto>> GetForEmployees(IReadOnlyList<Guid> employeeIds, CancellationToken cancellationToken)
        => await Project(_db.LeaveRequests
                .Where(l => employeeIds.Contains(l.EmployeeId))
                .OrderByDescending(l => l.RequestedAt))
            .ToListAsync(cancellationToken);

    // Ordering is applied by the caller before projecting, not after: EF Core
    // couldn't translate an OrderBy applied to the already-projected DTO shape
    // (it tried to reconstruct the record just to read one property back out of it).
    private IQueryable<LeaveRequestDto> Project(IQueryable<LeaveRequest> source)
        => source
            .AsNoTracking()
            .Join(_db.Employees.AsNoTracking(), l => l.EmployeeId, e => e.Id, (l, e) => new LeaveRequestDto(
                l.Id,
                l.EmployeeId,
                e.FirstName + " " + e.LastName,
                l.LeaveType.ToString(),
                l.StartDate,
                l.EndDate,
                l.Reason,
                l.Status.ToString(),
                l.RequestedAt));
}
