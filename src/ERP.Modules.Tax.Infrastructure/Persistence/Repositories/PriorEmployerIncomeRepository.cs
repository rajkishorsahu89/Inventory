using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Repositories;

public class PriorEmployerIncomeRepository : IPriorEmployerIncomeRepository
{
    private readonly TaxDbContext _db;

    public PriorEmployerIncomeRepository(TaxDbContext db)
    {
        _db = db;
    }

    public Task<PriorEmployerIncome?> GetById(Guid id, CancellationToken cancellationToken)
        => _db.PriorEmployerIncomes.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PriorEmployerIncome>> GetForEmployeeAndFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await _db.PriorEmployerIncomes
            .Where(e => e.EmployeeId == employeeId && e.FinancialYearStartYear == financialYearStartYear)
            .OrderBy(e => e.SubmittedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PriorEmployerIncome>> GetVerifiedForEmployeeAndFinancialYear(
        Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await _db.PriorEmployerIncomes
            .Where(e => e.EmployeeId == employeeId && e.FinancialYearStartYear == financialYearStartYear && e.Status == PriorEmployerIncomeStatus.Verified)
            .ToListAsync(cancellationToken);

    public Task Add(PriorEmployerIncome entry, CancellationToken cancellationToken)
    {
        _db.PriorEmployerIncomes.Add(entry);
        return Task.CompletedTask;
    }
}
