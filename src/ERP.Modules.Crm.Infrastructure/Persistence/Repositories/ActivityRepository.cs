using ERP.Modules.Crm.Domain.Activities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Repositories;

public class ActivityRepository : IActivityRepository
{
    private readonly CrmDbContext _db;

    public ActivityRepository(CrmDbContext db)
    {
        _db = db;
    }

    public Task Add(CrmActivity activity, CancellationToken cancellationToken)
    {
        _db.Activities.Add(activity);
        return Task.CompletedTask;
    }

    public Task<CrmActivity?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Activities.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
}
