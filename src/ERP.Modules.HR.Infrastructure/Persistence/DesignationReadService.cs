using ERP.Modules.HR.Application.Designations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class DesignationReadService : IDesignationReadService
{
    private readonly HrDbContext _db;

    public DesignationReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DesignationDto>> GetAll(CancellationToken cancellationToken)
        => await _db.Designations
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DesignationDto(d.Id, d.Name))
            .ToListAsync(cancellationToken);
}
