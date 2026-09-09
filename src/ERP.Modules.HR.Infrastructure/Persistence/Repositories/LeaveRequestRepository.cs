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
}
