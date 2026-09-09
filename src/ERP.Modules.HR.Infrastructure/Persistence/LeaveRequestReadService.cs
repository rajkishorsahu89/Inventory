using ERP.Modules.HR.Application.Leave.GetLeaveRequestsForEmployee;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class LeaveRequestReadService : ILeaveRequestReadService
{
    private readonly HrDbContext _db;

    public LeaveRequestReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<LeaveRequestDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.LeaveRequests
            .AsNoTracking()
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.RequestedAt)
            .Select(l => new LeaveRequestDto(
                l.Id, l.EmployeeId, l.LeaveType.ToString(), l.StartDate, l.EndDate, l.Reason, l.Status.ToString(), l.RequestedAt))
            .ToListAsync(cancellationToken);
}
