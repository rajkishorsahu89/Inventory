using ERP.Modules.Payroll.Application.Bonuses;
using ERP.Modules.Payroll.Domain.Bonuses;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence;

public class BonusReadService : IBonusReadService
{
    private readonly PayrollDbContext _db;

    public BonusReadService(PayrollDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BonusDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await Project(_db.Bonuses.AsNoTracking()
                .Where(b => b.EmployeeId == employeeId)
                .OrderByDescending(b => b.GrantedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BonusDto>> GetAll(CancellationToken cancellationToken)
        => await Project(_db.Bonuses.AsNoTracking().OrderByDescending(b => b.GrantedAt))
            .ToListAsync(cancellationToken);

    private static IQueryable<BonusDto> Project(IQueryable<Bonus> query)
        => query.Select(b => new BonusDto(b.Id, b.EmployeeId, b.Amount, b.Reason, b.GrantedBy, b.GrantedAt, b.Status.ToString()));
}
