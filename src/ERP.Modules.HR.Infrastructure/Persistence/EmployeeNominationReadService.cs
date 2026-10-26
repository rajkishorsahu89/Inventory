using ERP.Modules.HR.Application.Employees.Nominations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class EmployeeNominationReadService : IEmployeeNominationReadService
{
    private readonly HrDbContext _db;

    public EmployeeNominationReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<EmployeeNominationDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.EmployeeNominations
            .AsNoTracking()
            .Where(n => n.EmployeeId == employeeId)
            .OrderBy(n => n.NominationType).ThenBy(n => n.Name)
            .Select(n => new EmployeeNominationDto(n.Id, n.Name, n.Relationship, n.SharePercentage, n.NominationType, n.DateOfBirth))
            .ToListAsync(cancellationToken);
}
