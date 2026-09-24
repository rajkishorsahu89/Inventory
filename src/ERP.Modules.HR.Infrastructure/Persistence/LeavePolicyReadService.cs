using ERP.Modules.HR.Application.Leave;
using ERP.Modules.HR.Domain.Leave;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class LeavePolicyReadService : ILeavePolicyReadService
{
    private readonly HrDbContext _db;

    public LeavePolicyReadService(HrDbContext db)
    {
        _db = db;
    }

    // No rows configured yet for this tenant -> the built-in defaults apply, same
    // "nothing configured means the fallback catalog is in effect" shape as Tax
    // Slabs. Once a tenant creates even one LeavePolicy row, only its own
    // configured rows are returned — same threshold TaxSlabsController's frontend
    // page already documents ("leave this empty to use the built-in default
    // table").
    public async Task<IReadOnlyList<LeavePolicyDto>> GetAll(CancellationToken cancellationToken)
    {
        var configured = await _db.LeavePolicies.AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new LeavePolicyDto(p.Id, p.Code, p.Name, p.AnnualDays, p.CarryForwardLimit, p.IsActive))
            .ToListAsync(cancellationToken);

        if (configured.Count > 0) return configured;

        return DefaultLeavePolicies.Seed
            .Select(d => new LeavePolicyDto(Guid.Empty, d.Code, d.Name, d.AnnualDays, 0, true))
            .ToList();
    }
}
