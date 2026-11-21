using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class LeaveCarryForwardRecordRepository : ILeaveCarryForwardRecordRepository
{
    private readonly HrDbContext _db;

    public LeaveCarryForwardRecordRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<bool> ExistsForYearAsync(Guid tenantId, int year, CancellationToken ct) =>
        _db.LeaveCarryForwardRecords
            .IgnoreQueryFilters()
            .AnyAsync(r => r.TenantId == tenantId && r.Year == year, ct);

    public async Task<IReadOnlyList<LeaveCarryForwardRecord>> GetForEmployeeAsync(
        Guid employeeId, int year, CancellationToken ct) =>
        await _db.LeaveCarryForwardRecords
            .Where(r => r.EmployeeId == employeeId && r.Year == year)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<(Guid EmployeeId, string LeaveType)>> GetAllEmployeeLeaveTypesAsync(
        Guid tenantId, CancellationToken ct)
    {
        var rows = await _db.LeaveCarryForwardRecords
            .IgnoreQueryFilters()
            .Where(r => r.TenantId == tenantId)
            .Select(r => new { r.EmployeeId, r.LeaveType })
            .Distinct()
            .ToListAsync(ct);
        return rows.Select(r => (r.EmployeeId, r.LeaveType)).ToList();
    }

    public void Add(LeaveCarryForwardRecord record) => _db.LeaveCarryForwardRecords.Add(record);
}
