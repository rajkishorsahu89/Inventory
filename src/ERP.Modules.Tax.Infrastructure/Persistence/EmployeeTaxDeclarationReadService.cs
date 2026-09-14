using ERP.Modules.Tax.Application.TaxDeclarations;
using ERP.Modules.Tax.Domain.TaxDeclarations;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.Infrastructure.Persistence;

public class EmployeeTaxDeclarationReadService : IEmployeeTaxDeclarationReadService
{
    private readonly TaxDbContext _db;

    public EmployeeTaxDeclarationReadService(TaxDbContext db)
    {
        _db = db;
    }

    public async Task<EmployeeTaxDeclarationDto?> GetForEmployeeAndFinancialYear(Guid employeeId, int financialYearStartYear, CancellationToken cancellationToken)
        => await Project(_db.EmployeeTaxDeclarations.AsNoTracking()
                .Where(d => d.EmployeeId == employeeId && d.FinancialYearStartYear == financialYearStartYear))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<EmployeeTaxDeclarationDto>> GetPending(CancellationToken cancellationToken)
        => await Project(_db.EmployeeTaxDeclarations.AsNoTracking()
                .Where(d => d.Status == TaxDeclarationStatus.Submitted)
                .OrderBy(d => d.SubmittedAt))
            .ToListAsync(cancellationToken);

    private static IQueryable<EmployeeTaxDeclarationDto> Project(IQueryable<EmployeeTaxDeclaration> query)
        => query.Select(d => new EmployeeTaxDeclarationDto(
            d.Id, d.EmployeeId, d.FinancialYearStartYear, d.RentPaidAnnual, d.IsMetroCity,
            d.Section80CAmount, d.Section80DSelfAndFamily, d.Section80DParents, d.Regime.ToString(),
            d.Status.ToString(), d.SubmittedAt, d.RejectionReason));
}
