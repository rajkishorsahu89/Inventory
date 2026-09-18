using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence.Repositories;

public class InterviewRepository : IInterviewRepository
{
    private readonly HrDbContext _db;

    public InterviewRepository(HrDbContext db)
    {
        _db = db;
    }

    public Task<Interview?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.Interviews.SingleOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task Add(Interview interview, CancellationToken cancellationToken)
    {
        _db.Interviews.Add(interview);
        return Task.CompletedTask;
    }
}
