using ERP.Modules.Tax.Application.TaxProofDocuments;
using ERP.Modules.Tax.Domain.TaxProofDocuments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class EmployeeProofSubmissionReadService : IEmployeeProofSubmissionReadService
{
    private readonly TaxDbContext _db;

    public EmployeeProofSubmissionReadService(TaxDbContext db) => _db = db;

    public async Task<EmployeeProofSubmissionDto?> GetByEmployeeAndYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await _db.EmployeeProofSubmissions.AsNoTracking()
            .Where(s => s.EmployeeId == employeeId && s.FinancialYearStartYear == financialYearStartYear)
            .Select(s => new EmployeeProofSubmissionDto(s.Id, s.EmployeeId, s.FinancialYearStartYear, s.Status.ToString(), s.SubmittedAt, s.UpdatedAt, s.ReviewedAt, s.ReviewNotes))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeProofSubmissionDto>> GetAllForYear(int financialYearStartYear, CancellationToken cancellationToken)
        => await _db.EmployeeProofSubmissions.AsNoTracking()
            .Where(s => s.FinancialYearStartYear == financialYearStartYear)
            .Select(s => new EmployeeProofSubmissionDto(s.Id, s.EmployeeId, s.FinancialYearStartYear, s.Status.ToString(), s.SubmittedAt, s.UpdatedAt, s.ReviewedAt, s.ReviewNotes))
            .ToListAsync(cancellationToken);
}
