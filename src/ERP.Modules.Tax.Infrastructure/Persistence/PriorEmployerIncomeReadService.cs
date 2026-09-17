using ERP.Modules.Tax.Application.PriorEmployerIncomes;
using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class PriorEmployerIncomeReadService : IPriorEmployerIncomeReadService
{
    private readonly TaxDbContext _db;

    public PriorEmployerIncomeReadService(TaxDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PriorEmployerIncomeDto>> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await Project(_db.PriorEmployerIncomes.AsNoTracking()
                .Where(e => e.EmployeeId == employeeId && e.FinancialYearStartYear == financialYearStartYear)
                .OrderBy(e => e.SubmittedAt))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PriorEmployerIncomeDto>> GetPending(CancellationToken cancellationToken)
        => await Project(_db.PriorEmployerIncomes.AsNoTracking()
                .Where(e => e.Status == PriorEmployerIncomeStatus.Submitted)
                .OrderBy(e => e.SubmittedAt))
            .ToListAsync(cancellationToken);

    private static IQueryable<PriorEmployerIncomeDto> Project(IQueryable<PriorEmployerIncome> query)
        => query.Select(e => new PriorEmployerIncomeDto(
            e.Id, e.EmployeeId, e.FinancialYearStartYear, e.EmployerName, e.IncomeEarned, e.TaxDeducted,
            e.Status.ToString(), e.SubmittedAt, e.RejectionReason));
}
