using ERP.Modules.Tax.Domain.TaxProofDocuments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class EmployeeProofSubmissionRepository : IEmployeeProofSubmissionRepository
{
    private readonly TaxDbContext _db;

    public EmployeeProofSubmissionRepository(TaxDbContext db) => _db = db;

    public async Task<EmployeeProofSubmission?> GetByEmployeeAndYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await _db.EmployeeProofSubmissions
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.FinancialYearStartYear == financialYearStartYear, cancellationToken);

    public void Add(EmployeeProofSubmission submission)
        => _db.EmployeeProofSubmissions.Add(submission);
}
