using ERP.Modules.HR.Domain.JobHistory;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class EmployeeJobHistoryRepository : IEmployeeJobHistoryRepository
{
    private readonly HrDbContext _db;

    public EmployeeJobHistoryRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task Add(EmployeeJobHistory entry, CancellationToken cancellationToken)
    {
        _db.EmployeeJobHistoryEntries.Add(entry);
        return Task.CompletedTask;
    }
}
