using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class LeaveEncashmentRequestRepository : ILeaveEncashmentRequestRepository
{
    private readonly HrDbContext _db;

    public LeaveEncashmentRequestRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(LeaveEncashmentRequest request, CancellationToken cancellationToken)
    {
        _db.LeaveEncashmentRequests.Add(request);
        return Task.CompletedTask;
    }

    public Task<LeaveEncashmentRequest?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.LeaveEncashmentRequests.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LeaveEncashmentRequest>> GetAll(CancellationToken cancellationToken)
        => await _db.LeaveEncashmentRequests.OrderByDescending(r => r.RequestedAt).ToListAsync(cancellationToken);
}
