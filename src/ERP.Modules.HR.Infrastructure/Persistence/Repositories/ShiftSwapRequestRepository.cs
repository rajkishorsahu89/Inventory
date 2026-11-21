using ERP.Modules.HR.Domain.ShiftSwap;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class ShiftSwapRequestRepository : IShiftSwapRequestRepository
{
    private readonly HrDbContext _db;

    public ShiftSwapRequestRepository(HrDbContext db) => _db = db;

    public Task<ShiftSwapRequest?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.ShiftSwapRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<ShiftSwapRequest>> GetForEmployeeAsync(Guid employeeId, CancellationToken ct) =>
        await _db.ShiftSwapRequests
            .Where(r => r.RequestingEmployeeId == employeeId || r.TargetEmployeeId == employeeId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ShiftSwapRequest>> GetPendingManagerApprovalAsync(CancellationToken ct) =>
        await _db.ShiftSwapRequests
            .Where(r => r.Status == ShiftSwapStatus.PeerApproved)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync(ct);

    public void Add(ShiftSwapRequest request) => _db.ShiftSwapRequests.Add(request);
}
