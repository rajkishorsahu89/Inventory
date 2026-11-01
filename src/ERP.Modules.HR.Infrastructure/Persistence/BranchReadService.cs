using ERP.Modules.HR.Application.Branches;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class BranchReadService : IBranchReadService
{
    private readonly HrDbContext _db;

    public BranchReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BranchDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Branches
            .AsNoTracking()
            .OrderBy(b => b.Name)
            .Select(b => new BranchDto(b.Id, b.Name, b.Latitude, b.Longitude))
            .ToListAsync(cancellationToken);
}
