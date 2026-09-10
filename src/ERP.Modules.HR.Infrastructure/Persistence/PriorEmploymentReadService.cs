using ERP.Modules.HR.Application.Employees.PriorEmployment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class PriorEmploymentReadService : IPriorEmploymentReadService
{
    private readonly HrDbContext _db;

    public PriorEmploymentReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PriorEmploymentDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.PriorEmploymentEntries
            .AsNoTracking()
            .Where(p => p.EmployeeId == employeeId)
            .OrderByDescending(p => p.StartDate)
            .Select(p => new PriorEmploymentDto(p.Id, p.CompanyName, p.JobTitle, p.StartDate, p.EndDate))
            .ToListAsync(cancellationToken);
}
