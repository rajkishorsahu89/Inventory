using ERP.Modules.Payroll.Domain.SalaryRevisions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Repositories;

public class SalaryRevisionRequestRepository : ISalaryRevisionRequestRepository
{
    private readonly PayrollDbContext _db;

    public SalaryRevisionRequestRepository(PayrollDbContext db)
    {
        _db = db;
    }

    public Task<SalaryRevisionRequest?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.SalaryRevisionRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task Add(SalaryRevisionRequest request, CancellationToken cancellationToken)
    {
        _db.SalaryRevisionRequests.Add(request);
        return Task.CompletedTask;
    }
}
