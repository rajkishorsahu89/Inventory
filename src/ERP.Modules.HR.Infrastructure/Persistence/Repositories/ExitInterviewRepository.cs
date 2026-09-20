using ERP.Modules.HR.Domain.Offboarding;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class ExitInterviewRepository : IExitInterviewRepository
{
    private readonly HrDbContext _db;

    public ExitInterviewRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<ExitInterview?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => _db.ExitInterviews.SingleOrDefaultAsync(i => i.EmployeeId == employeeId, cancellationToken);

    public Task Add(ExitInterview exitInterview, CancellationToken cancellationToken)
    {
        _db.ExitInterviews.Add(exitInterview);
        return Task.CompletedTask;
    }
}
