using ERP.Modules.HR.Application.Offboarding;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.HR.Infrastructure.Persistence;

public class ExitInterviewReadService : IExitInterviewReadService
{
    private readonly HrDbContext _db;

    public ExitInterviewReadService(HrDbContext db)
    {
        _db = db;
    }

    public Task<ExitInterviewDto?> GetByEmployeeId(Guid employeeId, CancellationToken cancellationToken)
        => _db.ExitInterviews
            .AsNoTracking()
            .Where(i => i.EmployeeId == employeeId)
            .Select(i => new ExitInterviewDto(
                i.Id, i.EmployeeId, i.Reason.ToString(), i.Feedback, i.RehireEligible, i.Sentiment.ToString(), i.ConductedByUserId, i.ConductedAt))
            .SingleOrDefaultAsync(cancellationToken);
}
