using ERP.Modules.HR.Domain.Certifications;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class CertificationRepository : ICertificationRepository
{
    private readonly HrDbContext _db;

    public CertificationRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Certification?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Certifications.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task Add(Certification certification, CancellationToken cancellationToken)
    {
        _db.Certifications.Add(certification);
        return Task.CompletedTask;
    }

    public Task Remove(Certification certification, CancellationToken cancellationToken)
    {
        _db.Certifications.Remove(certification);
        return Task.CompletedTask;
    }
}
