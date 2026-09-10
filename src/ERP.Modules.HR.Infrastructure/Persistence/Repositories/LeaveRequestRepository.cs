using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly HrDbContext _db;

    public LeaveRequestRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<LeaveRequest?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.LeaveRequests.SingleOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task Add(LeaveRequest leaveRequest, CancellationToken cancellationToken)
    {
        _db.LeaveRequests.Add(leaveRequest);
        return Task.CompletedTask;
    }

    public Task<bool> HasOverlapping(Guid employeeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
        => _db.LeaveRequests
            .AsNoTracking()
            .Where(l => l.EmployeeId == employeeId)
            .Where(l => l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
            .AnyAsync(l => l.StartDate <= endDate && l.EndDate >= startDate, cancellationToken);

    public async Task<IReadOnlyList<LeaveRequest>> GetApprovedForEmployeeInYear(
        Guid employeeId, LeaveType leaveType, int year, CancellationToken cancellationToken)
    {
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);

        return await _db.LeaveRequests
            .Where(l => l.EmployeeId == employeeId && l.LeaveType == leaveType && l.Status == LeaveStatus.Approved)
            .Where(l => l.StartDate >= yearStart && l.StartDate <= yearEnd)
            .ToListAsync(cancellationToken);
    }
}
