using ERP.Modules.HR.Application.Certifications;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class CertificationReadService : ICertificationReadService
{
    private readonly HrDbContext _db;

    public CertificationReadService(HrDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CertificationDto>> GetForEmployee(Guid employeeId, CancellationToken cancellationToken)
        => await _db.Certifications
            .AsNoTracking()
            .Where(c => c.EmployeeId == employeeId)
            .OrderByDescending(c => c.IssuedOn)
            .Select(c => new CertificationDto(c.Id, c.EmployeeId, c.Name, c.IssuingOrganization, c.IssuedOn, c.ExpiresOn))
            .ToListAsync(cancellationToken);

    // Materialized in two steps rather than a join in one query — same reasoning
    // as AssetReadService: employee count per tenant is small enough that a
    // second in-memory lookup is simpler than getting the join's translation right.
    public async Task<IReadOnlyList<ExpiringCertificationDto>> GetExpiring(int withinDays, CancellationToken cancellationToken)
    {
        var cutoff = DateOnly.FromDateTime(DateTimeOffset.UtcNow.Date).AddDays(withinDays);

        var certifications = await _db.Certifications
            .AsNoTracking()
            .Where(c => c.ExpiresOn != null && c.ExpiresOn <= cutoff)
            .OrderBy(c => c.ExpiresOn)
            .ToListAsync(cancellationToken);

        var employeeIds = certifications.Select(c => c.EmployeeId).Distinct().ToList();
        var employeeNames = await _db.Employees.AsNoTracking()
            .Where(e => employeeIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.FirstName + " " + e.LastName, cancellationToken);

        return certifications.Select(c => new ExpiringCertificationDto(
            c.Id, c.EmployeeId, employeeNames.GetValueOrDefault(c.EmployeeId, "Unknown employee"),
            c.Name, c.IssuingOrganization, c.ExpiresOn!.Value)).ToList();
    }
}
