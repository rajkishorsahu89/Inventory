using ERP.Modules.HR.Domain.PriorEmployments;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class PriorEmploymentRepository : IPriorEmploymentRepository
{
    private readonly HrDbContext _db;

    public PriorEmploymentRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(PriorEmployment entry, CancellationToken cancellationToken)
    {
        _db.PriorEmploymentEntries.Add(entry);
        return Task.CompletedTask;
    }
}
